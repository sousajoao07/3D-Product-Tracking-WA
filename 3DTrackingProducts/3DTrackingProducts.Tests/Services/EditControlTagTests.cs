using _3DTrackingProducts.Api.Controllers;
using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Dtos;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Persistence;
using _3DTrackingProducts.Api.Resources;
using AutoMapper;
using FakeItEasy;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;
using Xunit;

namespace _3DTrackingProductsTests.Services
{
    /// <summary>
    /// Covers editing a control tag against real repositories. The update used to write only the
    /// description - the room in the body was mapped and then dropped - so the web app's edit dialog
    /// appeared to do nothing whenever the room was what changed.
    /// </summary>
    public class EditControlTagTests
    {
        private const string Epc = "EPC_CONTROL_A1";

        private static readonly Guid OfficeId = Guid.NewGuid();
        private static readonly Guid WarehouseId = Guid.NewGuid();

        private static async Task<ApplicationDbContext> NewSeededContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            var context = new ApplicationDbContext(options);
            context.Database.EnsureCreated();

            context.Rooms.Add(new Room { id = OfficeId, Name = "Office", Width = 3.6, Length = 4 });
            context.Rooms.Add(new Room { id = WarehouseId, Name = "Warehouse", Width = 10, Length = 20 });
            context.ControlTags.Add(new ControlTag { EPC = Epc, Description = "floor", RoomId = OfficeId });
            await context.SaveChangesAsync();

            return context;
        }

        private static ControlTagController NewController(ApplicationDbContext context) =>
            new ControlTagController(A.Fake<ILogger<LogController>>(), new UnitOfWork(context), A.Fake<IMapper>());

        [Fact]
        public async Task Update_WritesBothTheDescriptionAndTheRoom()
        {
            var context = await NewSeededContext();

            var result = await NewController(context).Update(Epc, new ControlTagResource
            {
                Epc = Epc,
                Description = "shelf A1",
                RoomId = WarehouseId.ToString()
            });

            var dto = (ControlTagDto)result.Should().BeOfType<OkObjectResult>().Subject.Value!;
            dto.Description.Should().Be("shelf A1");
            dto.Room.Should().Be("Warehouse");

            var stored = await context.ControlTags.FindAsync(Epc);
            stored!.Description.Should().Be("shelf A1");
            stored.RoomId.Should().Be(WarehouseId, "moving the tag to another room is the whole point of the edit");
        }

        [Fact]
        public async Task Update_KeepsTheEpcFromTheRoute_EvenWhenTheBodyCarriesAnother()
        {
            // The EPC is the primary key and what a RackPosition binds to; letting the body rewrite
            // it would orphan the slot the tag marks.
            var context = await NewSeededContext();

            var result = await NewController(context).Update(Epc, new ControlTagResource
            {
                Epc = "EPC_SOMETHING_ELSE",
                Description = "shelf A1",
                RoomId = OfficeId.ToString()
            });

            ((ControlTagDto)((OkObjectResult)result).Value!).Epc.Should().Be(Epc);
            (await context.ControlTags.FindAsync("EPC_SOMETHING_ELSE")).Should().BeNull();
            (await context.ControlTags.FindAsync(Epc)).Should().NotBeNull();
        }

        [Fact]
        public async Task Update_ForATagThatDoesNotExist_ReturnsNotFound()
        {
            var context = await NewSeededContext();

            var result = await NewController(context).Update("EPC_UNKNOWN", new ControlTagResource
            {
                Epc = "EPC_UNKNOWN",
                Description = "shelf A1",
                RoomId = OfficeId.ToString()
            });

            result.Should().BeOfType<NotFoundObjectResult>();
        }

        [Fact]
        public async Task Update_ForARoomThatDoesNotExist_ReturnsNotFound_RatherThanFailingOnSave()
        {
            var context = await NewSeededContext();

            var result = await NewController(context).Update(Epc, new ControlTagResource
            {
                Epc = Epc,
                Description = "shelf A1",
                RoomId = Guid.NewGuid().ToString()
            });

            result.Should().BeOfType<NotFoundObjectResult>();
            (await context.ControlTags.FindAsync(Epc))!.Description.Should().Be("floor");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not-a-guid")]
        public async Task Update_WithoutAUsableRoomId_ReturnsBadRequest(string? roomId)
        {
            var context = await NewSeededContext();

            var result = await NewController(context).Update(Epc, new ControlTagResource
            {
                Epc = Epc,
                Description = "shelf A1",
                RoomId = roomId!
            });

            result.Should().BeOfType<BadRequestObjectResult>();
        }

        [Fact]
        public async Task Update_WithoutADescription_ReturnsBadRequest()
        {
            // Description is [Required] on the entity, so an empty one would only fail at save time.
            var context = await NewSeededContext();

            var result = await NewController(context).Update(Epc, new ControlTagResource
            {
                Epc = Epc,
                Description = "",
                RoomId = OfficeId.ToString()
            });

            result.Should().BeOfType<BadRequestObjectResult>();
        }

        [Fact]
        public async Task Delete_ForAnEpcThatDoesNotExist_ReturnsNotFound()
        {
            // This used to index the first element of an empty result and throw a 500.
            var context = await NewSeededContext();

            var result = await NewController(context).Delete("EPC_UNKNOWN");

            result.Should().BeOfType<NotFoundObjectResult>();
        }

        [Fact]
        public async Task Delete_RemovesTheControlTag()
        {
            var context = await NewSeededContext();

            var result = await NewController(context).Delete(Epc);

            result.Should().BeOfType<OkResult>();
            (await context.ControlTags.FindAsync(Epc)).Should().BeNull();
        }
    }
}
