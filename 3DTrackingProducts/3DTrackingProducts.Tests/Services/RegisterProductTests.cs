using _3DTrackingProducts.Api.Controllers;
using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Dtos;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Persistence;
using _3DTrackingProducts.Api.Resources;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace _3DTrackingProductsTests.Services
{
    /// <summary>
    /// Covers the registration flow the handheld app drives: aim at the control tag to resolve the
    /// rack slot, then record the product against it.
    /// </summary>
    public class RegisterProductTests
    {
        private const string ControlTagEpc = "EPC_CONTROL_A1";
        private const string ProductEpc = "EPC_PRODUCT";

        private static async Task<ApplicationDbContext> NewSeededContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            var context = new ApplicationDbContext(options);
            context.Database.EnsureCreated();

            var roomId = Guid.NewGuid();
            context.Rooms.Add(new Room { id = roomId, Name = "Office", Width = 3.6, Length = 4 });
            context.Categories.Add(new Category { Id = 1, Name = "Mold" });
            context.Tags.Add(new Tag { EPC = ProductEpc, CategoryId = 1 });
            context.ControlTags.Add(new ControlTag { EPC = ControlTagEpc, Description = "floor", RoomId = roomId });
            context.Racks.Add(new Rack { Id = 1, Name = "Rack 1", Lines = 2, Columns = 2, RoomId = roomId, PositionX = 1, PositionY = 2 });
            context.RackPositions.Add(new RackPosition { Id = 1, Line = 2, Column = 1, RackId = 1, EPC = ControlTagEpc, Distance = 0.4f });
            await context.SaveChangesAsync();

            return context;
        }

        private static RackPositionController NewController(ApplicationDbContext context) =>
            new RackPositionController(new UnitOfWork(context));

        [Fact]
        public async Task GetByControlTag_ResolvesTheRackSlotTheOperatorIsStandingAt()
        {
            var context = await NewSeededContext();

            var result = await NewController(context).GetByControlTag(ControlTagEpc);

            var dto = (RackPositionDto)result.Should().BeOfType<OkObjectResult>().Subject.Value!;
            dto.Line.Should().Be(2);
            dto.Column.Should().Be(1);
            dto.Rack!.Name.Should().Be("Rack 1");
            dto.Rack.Room.Should().Be("Office");
        }

        [Fact]
        public async Task GetByControlTag_ForAnUnassignedControlTag_ReturnsNotFound()
        {
            var context = await NewSeededContext();

            var result = await NewController(context).GetByControlTag("EPC_NOT_ASSIGNED");

            result.Should().BeOfType<NotFoundObjectResult>();
        }

        [Fact]
        public async Task RegisterProduct_RecordsTheProductAgainstTheControlTagsPosition()
        {
            var context = await NewSeededContext();

            var result = await NewController(context).RegisterProduct(new RegisterProductResource
            {
                ControlTagEpc = ControlTagEpc,
                TagEpc = ProductEpc,
                Distance = 1.45f
            });

            result.Should().BeOfType<CreatedAtActionResult>();
            var stored = context.RackPositionsTags.Single();
            stored.RackPositionId.Should().Be(1);
            stored.TagEpc.Should().Be(ProductEpc);
            stored.Distance.Should().Be(1.45f);
        }

        [Fact]
        public async Task RegisterProduct_AppendsHistoryRatherThanReplacing()
        {
            // A product moving between slots must leave a trail; the newest entry is its location.
            var context = await NewSeededContext();
            var controller = NewController(context);

            await controller.RegisterProduct(new RegisterProductResource { ControlTagEpc = ControlTagEpc, TagEpc = ProductEpc, Distance = 1.0f });
            await controller.RegisterProduct(new RegisterProductResource { ControlTagEpc = ControlTagEpc, TagEpc = ProductEpc, Distance = 1.8f });

            context.RackPositionsTags.Should().HaveCount(2);
        }

        [Fact]
        public async Task RegisterProduct_ThenLookingUpTheTag_ReturnsTheSlotItWasStoredIn()
        {
            var context = await NewSeededContext();
            var controller = NewController(context);

            await controller.RegisterProduct(new RegisterProductResource { ControlTagEpc = ControlTagEpc, TagEpc = ProductEpc, Distance = 1.45f });

            var lookup = await controller.GetTagPosition(ProductEpc);

            var dto = (TagRackPositionDto)lookup.Should().BeOfType<OkObjectResult>().Subject.Value!;
            dto.Line.Should().Be(2);
            dto.Column.Should().Be(1);
            dto.RackName.Should().Be("Rack 1");
            dto.RoomName.Should().Be("Office");
        }

        [Fact]
        public async Task GetTagPositionHistory_ReturnsEveryRegistration_NewestFirst()
        {
            // Registrations are appended, never replaced, so a product re-scanned later shows up as a
            // second row rather than overwriting the first - this is what lets "where was it" be
            // answered for any point in time, not just "where is it now".
            var context = await NewSeededContext();
            var controller = NewController(context);

            await controller.RegisterProduct(new RegisterProductResource
            { ControlTagEpc = ControlTagEpc, TagEpc = ProductEpc, Distance = 1.0f });

            // Back-dated so the ordering assertion below is deterministic regardless of how close
            // together in wall-clock time the two registrations happen to land.
            context.RackPositionsTags.Single().Created = DateTime.Now.AddMinutes(-10);
            await context.SaveChangesAsync();

            await controller.RegisterProduct(new RegisterProductResource
            { ControlTagEpc = ControlTagEpc, TagEpc = ProductEpc, Distance = 1.45f });

            var result = await controller.GetTagPositionHistory(ProductEpc);

            var history = (System.Collections.Generic.List<TagRackPositionDto>)
                result.Should().BeOfType<OkObjectResult>().Subject.Value!;
            history.Should().HaveCount(2);
            history.Select(h => h.Distance).Should().ContainInOrder(1.45f, 1.0f);
        }

        [Fact]
        public async Task GetTagPositionHistory_EntriesCarryTheirOwnId_SoASingleOneCanBeDeleted()
        {
            var context = await NewSeededContext();
            var controller = NewController(context);

            await controller.RegisterProduct(new RegisterProductResource
            { ControlTagEpc = ControlTagEpc, TagEpc = ProductEpc, Distance = 1.0f });
            context.RackPositionsTags.Single().Created = DateTime.Now.AddMinutes(-10);
            await context.SaveChangesAsync();
            await controller.RegisterProduct(new RegisterProductResource
            { ControlTagEpc = ControlTagEpc, TagEpc = ProductEpc, Distance = 1.45f });

            var history = (System.Collections.Generic.List<TagRackPositionDto>)
                ((OkObjectResult)await controller.GetTagPositionHistory(ProductEpc)).Value!;
            history.Should().OnlyContain(h => h.Id > 0);

            // Deleting the older entry leaves the newer one - history is editable row by row.
            var older = history.Single(h => h.Distance == 1.0f);
            (await controller.DeleteRegistration(older.Id)).Should().BeOfType<NoContentResult>();

            var remaining = (System.Collections.Generic.List<TagRackPositionDto>)
                ((OkObjectResult)await controller.GetTagPositionHistory(ProductEpc)).Value!;
            remaining.Should().ContainSingle().Which.Distance.Should().Be(1.45f);
        }

        [Fact]
        public async Task GetRegistrationSummary_CountsProductsOnceAndRegistrationsEveryTime()
        {
            // The two numbers must not be the same: re-scanning a box adds a registration but not
            // a product, and a dashboard reporting "5 products" for one box scanned five times
            // would misrepresent what the warehouse holds.
            var context = await NewSeededContext();
            context.Tags.Add(new Tag { EPC = "EPC_PRODUCT_2", CategoryId = 1 });
            await context.SaveChangesAsync();
            var controller = NewController(context);

            await controller.RegisterProduct(new RegisterProductResource
            { ControlTagEpc = ControlTagEpc, TagEpc = ProductEpc, Distance = 1.0f });
            await controller.RegisterProduct(new RegisterProductResource
            { ControlTagEpc = ControlTagEpc, TagEpc = ProductEpc, Distance = 1.1f });
            await controller.RegisterProduct(new RegisterProductResource
            { ControlTagEpc = ControlTagEpc, TagEpc = "EPC_PRODUCT_2", Distance = 1.2f });

            var summary = (RegistrationSummaryDto)
                ((OkObjectResult)await controller.GetRegistrationSummary()).Value!;

            summary.ProductsPlaced.Should().Be(2);
            summary.Registrations.Should().Be(3);
        }

        [Fact]
        public async Task GetRegistrationSummary_IsZeroBeforeAnythingIsScanned()
        {
            var context = await NewSeededContext();

            var summary = (RegistrationSummaryDto)
                ((OkObjectResult)await NewController(context).GetRegistrationSummary()).Value!;

            summary.ProductsPlaced.Should().Be(0);
            summary.Registrations.Should().Be(0);
        }

        [Fact]
        public async Task GetTagPositionHistory_ReturnsNotFound_ForATagNeverRegistered()
        {
            var context = await NewSeededContext();

            var result = await NewController(context).GetTagPositionHistory("EPC_NEVER_REGISTERED");

            result.Should().BeOfType<NotFoundObjectResult>();
        }

        [Fact]
        public async Task DeleteRegistration_UndoesAMisScan()
        {
            var context = await NewSeededContext();
            var controller = NewController(context);

            var created = (RackPositionTagDto)((CreatedAtActionResult)await controller.RegisterProduct(
                new RegisterProductResource { ControlTagEpc = ControlTagEpc, TagEpc = ProductEpc, Distance = 1.45f })).Value!;

            var result = await controller.DeleteRegistration(created.Id);

            result.Should().BeOfType<NoContentResult>();
            context.RackPositionsTags.Should().BeEmpty();
        }

        [Fact]
        public async Task DeleteRegistration_ForAnUnknownId_ReturnsNotFound()
        {
            var context = await NewSeededContext();

            var result = await NewController(context).DeleteRegistration(999);

            result.Should().BeOfType<NotFoundObjectResult>();
        }

        [Fact]
        public async Task RegisterProduct_ForAnUnknownControlTag_ReturnsNotFound()
        {
            var context = await NewSeededContext();

            var result = await NewController(context).RegisterProduct(new RegisterProductResource
            {
                ControlTagEpc = "EPC_NOT_ASSIGNED",
                TagEpc = ProductEpc,
                Distance = 1.0f
            });

            result.Should().BeOfType<NotFoundObjectResult>();
            context.RackPositionsTags.Should().BeEmpty();
        }

        [Fact]
        public async Task RegisterProduct_ForAnUnregisteredProduct_ReturnsNotFound()
        {
            var context = await NewSeededContext();

            var result = await NewController(context).RegisterProduct(new RegisterProductResource
            {
                ControlTagEpc = ControlTagEpc,
                TagEpc = "EPC_NEVER_REGISTERED",
                Distance = 1.0f
            });

            result.Should().BeOfType<NotFoundObjectResult>();
            context.RackPositionsTags.Should().BeEmpty();
        }

        [Theory]
        [InlineData(null, ProductEpc)]
        [InlineData(ControlTagEpc, null)]
        [InlineData("", ProductEpc)]
        public async Task RegisterProduct_WithMissingEpcs_ReturnsBadRequest(string? controlTagEpc, string? tagEpc)
        {
            var context = await NewSeededContext();

            var result = await NewController(context).RegisterProduct(new RegisterProductResource
            {
                ControlTagEpc = controlTagEpc!,
                TagEpc = tagEpc!,
                Distance = 1.0f
            });

            result.Should().BeOfType<BadRequestObjectResult>();
        }
    }
}
