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
    /// A rack's position on the room floor is what tells an operator where to walk to find a
    /// product, so it has to land inside the room.
    /// </summary>
    public class RackPlacementTests
    {
        private static readonly Guid RoomId = Guid.NewGuid();

        private static async Task<ApplicationDbContext> NewSeededContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            var context = new ApplicationDbContext(options);
            context.Database.EnsureCreated();

            // A 3.6 m wide by 4 m long room, matching the shape of a real one.
            context.Rooms.Add(new Room { id = RoomId, Name = "Office", Width = 3.6, Length = 4 });
            await context.SaveChangesAsync();

            return context;
        }

        private static RackController NewController(ApplicationDbContext context) =>
            new RackController(new UnitOfWork(context));

        private static RackResource Placed(double x, double y) => new RackResource
        {
            Name = "Rack 1",
            Lines = 2,
            Columns = 2,
            PositionX = x,
            PositionY = y,
            RoomId = RoomId
        };

        [Fact]
        public async Task Create_StoresThePositionSoTheRackCanBeFoundInTheRoom()
        {
            var context = await NewSeededContext();

            var result = await NewController(context).Create(Placed(1.2, 3.4));

            var dto = (RackDto)result.Should().BeOfType<CreatedAtActionResult>().Subject.Value!;
            dto.PositionX.Should().Be(1.2);
            dto.PositionY.Should().Be(3.4);
        }

        [Theory]
        [InlineData(5.0, 2.0)]   // past the width
        [InlineData(1.0, 9.0)]   // past the length
        [InlineData(-1.0, 2.0)]  // behind the origin
        [InlineData(1.0, -2.0)]
        public async Task Create_RejectsAPositionOutsideTheRoom(double x, double y)
        {
            var context = await NewSeededContext();

            var result = await NewController(context).Create(Placed(x, y));

            result.Should().BeOfType<BadRequestObjectResult>();
            context.Racks.Should().BeEmpty();
        }

        [Fact]
        public async Task Create_AcceptsAPositionExactlyOnTheRoomEdge()
        {
            var context = await NewSeededContext();

            var result = await NewController(context).Create(Placed(3.6, 4));

            result.Should().BeOfType<CreatedAtActionResult>();
        }

        [Fact]
        public async Task Update_RejectsMovingARackOutsideTheRoom()
        {
            var context = await NewSeededContext();
            var controller = NewController(context);
            await controller.Create(Placed(1, 1));
            var rackId = context.Racks.Single().Id;

            var result = await controller.Update(rackId, new RackPatchResource { PositionX = 99 });

            result.Should().BeOfType<BadRequestObjectResult>();
            context.Racks.Single().PositionX.Should().Be(1, "the rejected move must not be applied");
        }

        [Fact]
        public async Task Update_MovingOnlyOneAxis_KeepsTheOther()
        {
            var context = await NewSeededContext();
            var controller = NewController(context);
            await controller.Create(Placed(1, 1));
            var rackId = context.Racks.Single().Id;

            await controller.Update(rackId, new RackPatchResource { PositionX = 2.5 });

            var rack = context.Racks.Single();
            rack.PositionX.Should().Be(2.5);
            rack.PositionY.Should().Be(1);
        }

        [Fact]
        public async Task Update_RenamingWithoutTouchingPosition_IsNotBlockedByBoundsChecking()
        {
            var context = await NewSeededContext();
            var controller = NewController(context);
            await controller.Create(Placed(1, 1));
            var rackId = context.Racks.Single().Id;

            var result = await controller.Update(rackId, new RackPatchResource { Name = "Renamed" });

            result.Should().BeOfType<OkObjectResult>();
            context.Racks.Single().Name.Should().Be("Renamed");
        }
    }
}
