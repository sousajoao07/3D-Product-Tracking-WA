using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace _3DTrackingProductsTests.Services
{
    /// <summary>
    /// The logs are posted by a reader service running on another machine, so they can arrive late
    /// or in bursts. These cover the three cases that behave differently because of that.
    /// </summary>
    public class ReadingWindowTests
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

        private static Log Read(string epc, int rssi, DateTime timestamp) => new Log
        {
            TagEPC = epc,
            RSSI = rssi,
            IPAddress = "127.0.0.1",
            Angle = 0,
            Timestamp = timestamp
        };

        [Fact]
        public async Task GetReadingWindow_WithNoLag_BehavesLikeAPlainWallClockWindow()
        {
            var context = NewContext();
            var now = DateTime.Now;
            context.Logs.AddRange(
                Read("RECENT", 190, now.AddSeconds(-2)),
                Read("RECENT", 190, now.AddSeconds(-4)),
                Read("OLD", 180, now.AddSeconds(-40)));
            await context.SaveChangesAsync();

            var window = await new UnitOfWork(context).Logs.GetReadingWindow(windowSeconds: 10, maxAgeSeconds: 60);

            window.Should().HaveCount(2);
            window.Select(l => l.TagEPC).Should().OnlyContain(epc => epc == "RECENT");
        }

        [Fact]
        public async Task GetReadingWindow_WhenTheReaderPostedLate_StillReturnsTheBurst()
        {
            // The reader buffered for half a minute and then flushed. A window measured from "now"
            // would find nothing; anchored to the newest read it returns the burst.
            var context = NewContext();
            var flushedAt = DateTime.Now.AddSeconds(-35);
            context.Logs.AddRange(
                Read("BURST", 190, flushedAt),
                Read("BURST", 191, flushedAt.AddSeconds(-3)),
                Read("BURST", 190, flushedAt.AddSeconds(-6)));
            await context.SaveChangesAsync();

            var window = await new UnitOfWork(context).Logs.GetReadingWindow(windowSeconds: 10, maxAgeSeconds: 60);

            window.Should().HaveCount(3);
        }

        [Fact]
        public async Task GetReadingWindow_WhenTheReaderHasBeenSilentTooLong_ReturnsNothing()
        {
            // Anchoring must not resurrect readings from a previous aiming position.
            var context = NewContext();
            var longAgo = DateTime.Now.AddSeconds(-300);
            context.Logs.AddRange(
                Read("STALE", 190, longAgo),
                Read("STALE", 191, longAgo.AddSeconds(-2)));
            await context.SaveChangesAsync();

            var window = await new UnitOfWork(context).Logs.GetReadingWindow(windowSeconds: 10, maxAgeSeconds: 60);

            window.Should().BeEmpty();
        }

        [Fact]
        public async Task GetReadingWindow_ExcludesReadsOlderThanTheWindowEvenWithinMaxAge()
        {
            var context = NewContext();
            var anchor = DateTime.Now.AddSeconds(-5);
            context.Logs.AddRange(
                Read("IN", 190, anchor),
                Read("OUT", 180, anchor.AddSeconds(-25)));
            await context.SaveChangesAsync();

            var window = await new UnitOfWork(context).Logs.GetReadingWindow(windowSeconds: 10, maxAgeSeconds: 120);

            window.Should().ContainSingle().Which.TagEPC.Should().Be("IN");
        }

        [Fact]
        public async Task GetReadingWindow_WhenSinceGiven_StartsThereInsteadOfCountingWindowSecondsBack()
        {
            // The product step of a scan passes the control tag's lastSeen: reads taken while the
            // antenna still pointed at the floor must not leak into the box's reading window.
            var context = NewContext();
            var now = DateTime.Now;
            var aimedAtFloorUntil = now.AddSeconds(-6);
            context.Logs.AddRange(
                Read("FLOOR_CONTAMINATION", 200, now.AddSeconds(-8)),
                Read("BOX", 180, now.AddSeconds(-4)),
                Read("BOX", 181, now.AddSeconds(-2)));
            await context.SaveChangesAsync();

            var window = await new UnitOfWork(context).Logs.GetReadingWindow(
                windowSeconds: 10, maxAgeSeconds: 60, since: aimedAtFloorUntil);

            window.Select(l => l.TagEPC).Should().OnlyContain(epc => epc == "BOX");
        }

        [Fact]
        public async Task GetReadingWindow_WhenSinceIsOlderThanMaxAge_MaxAgeStillBounds()
        {
            var context = NewContext();
            var now = DateTime.Now;
            context.Logs.AddRange(
                Read("STALE", 190, now.AddSeconds(-90)),
                Read("FRESH", 190, now.AddSeconds(-3)));
            await context.SaveChangesAsync();

            var window = await new UnitOfWork(context).Logs.GetReadingWindow(
                windowSeconds: 10, maxAgeSeconds: 60, since: now.AddSeconds(-120));

            window.Should().ContainSingle().Which.TagEPC.Should().Be("FRESH");
        }

        [Fact]
        public async Task GetReadingWindow_FiltersByReaderIpWhenGiven()
        {
            var context = NewContext();
            var now = DateTime.Now;
            var fromOtherReader = Read("OTHER", 190, now.AddSeconds(-1));
            fromOtherReader.IPAddress = "10.0.0.5";
            context.Logs.AddRange(Read("MINE", 190, now.AddSeconds(-1)), fromOtherReader);
            await context.SaveChangesAsync();

            var window = await new UnitOfWork(context).Logs.GetReadingWindow(
                windowSeconds: 10, maxAgeSeconds: 60, ipAddress: "127.0.0.1");

            window.Should().ContainSingle().Which.TagEPC.Should().Be("MINE");
        }
    }
}
