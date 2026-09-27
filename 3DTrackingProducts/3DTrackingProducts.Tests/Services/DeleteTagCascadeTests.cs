using _3DTrackingProducts.Api.Controllers;
using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Persistence;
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
    /// Exercises TagController.DeleteTag against real repositories rather than fakes, because the
    /// behaviour worth protecting lives in the database: Tag is FK'd from RackPositionTag with
    /// ON DELETE CASCADE, so a hard delete of a tag that was ever registered at a slot would take its
    /// whole location history down with it. DeleteTag is a soft delete for exactly this reason - see
    /// the comment on Tag.Deleted - and these tests are what would catch a regression back to a hard
    /// delete, which fakes (as the other DeleteTag tests use) cannot catch.
    /// </summary>
    public class DeleteTagCascadeTests
    {
        private static ApplicationDbContext NewContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            var context = new ApplicationDbContext(options);
            context.Database.EnsureCreated();
            return context;
        }

        private static TagController NewController(ApplicationDbContext context) =>
            new TagController(A.Fake<ILogger<TagController>>(), new UnitOfWork(context), A.Fake<IMapper>());

        [Fact]
        public async Task DeleteTag_SucceedsForATagThatWasNeverRead()
        {
            // A tag registered but never picked up by a reader has no logs and no positions. If the
            // soft delete treated "nothing else to touch" as failure, this would come back as a 500
            // and the tag could never be removed from the active list.
            var context = NewContext();
            context.Categories.Add(new Category { Id = 1, Name = "Mold" });
            context.Tags.Add(new Tag { EPC = "EPC_NEVER_READ", CategoryId = 1 });
            await context.SaveChangesAsync();

            var result = await NewController(context).DeleteTag("EPC_NEVER_READ");

            result.Should().BeAssignableTo<NoContentResult>();
            var tag = await context.Tags.FindAsync("EPC_NEVER_READ");
            tag.Should().NotBeNull("a soft delete flags the row, it does not remove it");
            tag!.Deleted.Should().BeTrue();
        }

        [Fact]
        public async Task DeleteTag_KeepsTheLogsAndPositionsItHad()
        {
            // Deleting used to purge these on the way out. Soft delete keeps everything - a retired
            // tag's history is still real history.
            var context = NewContext();
            context.Categories.Add(new Category { Id = 1, Name = "Mold" });
            context.Tags.Add(new Tag { EPC = "EPC_WITH_HISTORY", CategoryId = 1 });
            context.Logs.Add(new Log { TagEPC = "EPC_WITH_HISTORY", RSSI = 190, IPAddress = "127.0.0.1", Angle = 0 });
            context.TagPositions.Add(new TagPosition { TagEPC = "EPC_WITH_HISTORY", PairAntennaId = Guid.NewGuid() });
            await context.SaveChangesAsync();

            var result = await NewController(context).DeleteTag("EPC_WITH_HISTORY");

            result.Should().BeAssignableTo<NoContentResult>();
            (await context.Tags.FindAsync("EPC_WITH_HISTORY"))!.Deleted.Should().BeTrue();
            context.Logs.Should().ContainSingle(l => l.TagEPC == "EPC_WITH_HISTORY");
            context.TagPositions.Should().ContainSingle(tp => tp.TagEPC == "EPC_WITH_HISTORY");
        }

        [Fact]
        public async Task DeleteTag_DoesNotCascadeAwayItsRackPositionTagRegistrations()
        {
            // This is the regression this whole file exists to catch: Tag -> RackPositionTag is
            // ON DELETE CASCADE at the database level (ApplicationDbContext.OnModelCreating), so a
            // hard DELETE FROM Tags would silently take the product's entire location history with
            // it. Soft delete never issues that DELETE, so the registration survives.
            var context = NewContext();
            var roomId = Guid.NewGuid();
            context.Rooms.Add(new Room { id = roomId, Name = "Office" });
            context.Categories.Add(new Category { Id = 1, Name = "Mold" });
            context.Tags.Add(new Tag { EPC = "EPC_REGISTERED", CategoryId = 1 });
            context.ControlTags.Add(new ControlTag { EPC = "EPC_CONTROL", Description = "floor", RoomId = roomId });
            context.Racks.Add(new Rack { Id = 1, Name = "Rack 1", Lines = 1, Columns = 1, RoomId = roomId });
            context.RackPositions.Add(new RackPosition { Id = 1, Line = 1, Column = 1, RackId = 1, EPC = "EPC_CONTROL" });
            context.RackPositionsTags.Add(new RackPositionTag { Id = 1, RackPositionId = 1, TagEpc = "EPC_REGISTERED", Distance = 1.2f });
            await context.SaveChangesAsync();

            var result = await NewController(context).DeleteTag("EPC_REGISTERED");

            result.Should().BeAssignableTo<NoContentResult>();
            context.RackPositionsTags.Should().ContainSingle(rpt => rpt.TagEpc == "EPC_REGISTERED");
        }
    }
}
