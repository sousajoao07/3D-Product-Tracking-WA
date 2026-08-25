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
