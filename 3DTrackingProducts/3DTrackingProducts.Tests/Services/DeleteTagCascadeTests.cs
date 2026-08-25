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
    /// behaviour worth protecting lives in the repositories: they report success when there is
    /// nothing to delete. Faking them to return true, as the other DeleteTag tests do, cannot catch
    /// a regression there.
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
            // cascade treated "nothing to delete" as failure, this would come back as a 500 and the
            // tag could never be removed.
            var context = NewContext();
            context.Categories.Add(new Category { Id = 1, Name = "Mold" });
            context.Tags.Add(new Tag { EPC = "EPC_NEVER_READ", CategoryId = 1 });
            await context.SaveChangesAsync();

            var result = await NewController(context).DeleteTag("EPC_NEVER_READ");

            result.Should().BeAssignableTo<NoContentResult>();
            (await context.Tags.FindAsync("EPC_NEVER_READ")).Should().BeNull();
        }

        [Fact]
        public async Task DeleteTag_AlsoRemovesTheLogsAndPositionsItHad()
        {
            var context = NewContext();
            context.Categories.Add(new Category { Id = 1, Name = "Mold" });
            context.Tags.Add(new Tag { EPC = "EPC_WITH_HISTORY", CategoryId = 1 });
            context.Logs.Add(new Log { TagEPC = "EPC_WITH_HISTORY", RSSI = 190, IPAddress = "127.0.0.1", Angle = 0 });
            context.TagPositions.Add(new TagPosition { TagEPC = "EPC_WITH_HISTORY", PairAntennaId = Guid.NewGuid() });
            await context.SaveChangesAsync();

            var result = await NewController(context).DeleteTag("EPC_WITH_HISTORY");

            result.Should().BeAssignableTo<NoContentResult>();
            (await context.Tags.FindAsync("EPC_WITH_HISTORY")).Should().BeNull();
            context.Logs.Should().BeEmpty();
            context.TagPositions.Should().BeEmpty();
        }
    }
}
