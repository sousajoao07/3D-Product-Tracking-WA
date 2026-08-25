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
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace _3DTrackingProductsTests.Services
{
    /// <summary>
    /// Covers the batch endpoint the remote reader service posts to, using real repositories so the
    /// bulk lookups are actually exercised.
    /// </summary>
    public class LogBatchTests
    {
        private const string ReaderIp = "127.0.0.1";
        private const string KnownTag = "EPC_KNOWN_TAG";
        private const string KnownControlTag = "EPC_KNOWN_CONTROL";

        private static async Task<ApplicationDbContext> NewSeededContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            var context = new ApplicationDbContext(options);
            context.Database.EnsureCreated();

            var roomId = Guid.NewGuid();
            context.Rooms.Add(new Room { id = roomId, Name = "Office" });
            context.PairAntennas.Add(new PairAntenna { Id = Guid.NewGuid(), idRoom = roomId, antenna01IP = ReaderIp, antenna02IP = "127.0.0.2" });
            context.Categories.Add(new Category { Id = 1, Name = "Mold" });
            context.Tags.Add(new Tag { EPC = KnownTag, CategoryId = 1 });
            context.ControlTags.Add(new ControlTag { EPC = KnownControlTag, Description = "floor", RoomId = roomId });
            await context.SaveChangesAsync();

            return context;
        }

        private static LogController NewController(ApplicationDbContext context) =>
            new LogController(A.Fake<ILogger<LogController>>(), new UnitOfWork(context), A.Fake<IMapper>());

        private static LogResource Read(string epc, int rssi, string ip = ReaderIp) =>
            new LogResource { TagEPC = epc, RSSI = rssi, IPAddress = ip, Angle = 0 };

        private static LogBatchResultDto ResultOf(IActionResult result) =>
            (LogBatchResultDto)result.Should().BeOfType<OkObjectResult>().Subject.Value!;

        [Fact]
        public async Task AddLogs_StoresEveryKnownRead()
        {
            var context = await NewSeededContext();

            var result = await NewController(context).AddLogs(new List<LogResource>
            {
                Read(KnownTag, 190), Read(KnownTag, 191), Read(KnownControlTag, 198)
            });

            var summary = ResultOf(result);
            summary.Received.Should().Be(3);
            summary.Accepted.Should().Be(3);
            context.Logs.Should().HaveCount(3);
        }

        [Fact]
        public async Task AddLogs_RoutesControlTagsToTheControlTagColumn()
        {
            var context = await NewSeededContext();

            await NewController(context).AddLogs(new List<LogResource> { Read(KnownTag, 190), Read(KnownControlTag, 198) });

            context.Logs.Single(l => l.TagEPC == KnownTag).ControlTagEPC.Should().BeNull();
            context.Logs.Single(l => l.ControlTagEPC == KnownControlTag).TagEPC.Should().BeNull();
        }

        [Fact]
        public async Task AddLogs_DropsUnknownTagsWithoutFailingTheBatch()
        {
            var context = await NewSeededContext();

            var result = await NewController(context).AddLogs(new List<LogResource>
            {
                Read(KnownTag, 190), Read("EPC_A_STRANGER_WALKED_BY", 150)
            });

            var summary = ResultOf(result);
            summary.Accepted.Should().Be(1);
            summary.IgnoredUnknownTag.Should().Be(1);
            context.Logs.Should().ContainSingle();
        }

        [Fact]
        public async Task AddLogs_NamesUnregisteredReaderIps_BecauseThatIsAConfigurationError()
        {
            var context = await NewSeededContext();

            var result = await NewController(context).AddLogs(new List<LogResource>
            {
                Read(KnownTag, 190), Read(KnownTag, 190, ip: "10.9.9.9")
            });

            var summary = ResultOf(result);
            summary.Accepted.Should().Be(1);
            summary.RejectedUnknownAntenna.Should().Be(1);
            summary.UnknownAntennaIps.Should().ContainSingle().Which.Should().Be("10.9.9.9");
        }

        [Fact]
        public async Task AddLogs_AcceptsReadsFromTheSecondAntennaOfAPair()
        {
            var context = await NewSeededContext();

            var result = await NewController(context).AddLogs(new List<LogResource> { Read(KnownTag, 190, ip: "127.0.0.2") });

            ResultOf(result).Accepted.Should().Be(1);
        }

        [Fact]
        public async Task AddLogs_OnEmptyBatch_ReturnsBadRequest()
        {
            var context = await NewSeededContext();

            var result = await NewController(context).AddLogs(new List<LogResource>());

            result.Should().BeOfType<BadRequestObjectResult>();
        }

        [Fact]
        public async Task AddLogs_OverTheSizeCap_ReturnsBadRequestRatherThanSwampingTheDatabase()
        {
            var context = await NewSeededContext();
            var tooMany = Enumerable.Range(0, 1001).Select(_ => Read(KnownTag, 190)).ToList();

            var result = await NewController(context).AddLogs(tooMany);

            result.Should().BeOfType<BadRequestObjectResult>();
            context.Logs.Should().BeEmpty();
        }

        [Fact]
        public async Task AddLogs_BatchOfOnlyUnknownTags_StoresNothingButStillSucceeds()
        {
            var context = await NewSeededContext();

            var result = await NewController(context).AddLogs(new List<LogResource>
            {
                Read("EPC_UNKNOWN_1", 150), Read("EPC_UNKNOWN_2", 150)
            });

            var summary = ResultOf(result);
            summary.Accepted.Should().Be(0);
            summary.IgnoredUnknownTag.Should().Be(2);
            context.Logs.Should().BeEmpty();
        }
    }
}
