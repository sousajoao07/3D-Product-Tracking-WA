using _3DTrackingProducts.Api.Controllers;
using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Dtos;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Persistence;
using _3DTrackingProducts.Api.Resources;
using _3DTrackingProducts.Api.Utils;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace _3DTrackingProductsTests.Services
{
    /// <summary>
    /// Calibrating per room: a room's own measurements are stored, applied without rebuilding the
    /// API, and used for every distance estimated while scanning in that room - and only there.
    /// </summary>
    public class RoomCalibrationTests
    {
        private static readonly Guid Warehouse = Guid.NewGuid();
        private static readonly Guid Office = Guid.NewGuid();

        private static ApplicationDbContext NewContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            var context = new ApplicationDbContext(options);
            context.Database.EnsureCreated();

            context.Rooms.Add(new Room { id = Warehouse, Name = "Warehouse", Length = 10, Width = 10 });
            context.Rooms.Add(new Room { id = Office, Name = "Office", Length = 4, Width = 4 });
            context.SaveChanges();

            return context;
        }

        private static RFIDDistanceCalculatorController CalibrationController(ApplicationDbContext context) =>
            new RFIDDistanceCalculatorController(new UnitOfWork(context));

        private static TagReadingController ReadingController(ApplicationDbContext context) =>
            new TagReadingController(new UnitOfWork(context));

        private static RoomCalibrationResource Points(params (double Distance, double Rssi)[] points) =>
            new RoomCalibrationResource
            {
                Points = points.Select(p => new CalibrationPointResource { Distance = p.Distance, Rssi = p.Rssi }).ToList()
            };

        private static CalibrationInForceDto InForce(IActionResult result) =>
            (CalibrationInForceDto)result.Should().BeOfType<OkObjectResult>().Subject.Value!;

        // ── Applying and reading back ───────────────────────────────────────────

        [Fact]
        public async Task Apply_ThenGet_ReportsTheRoomsOwnCalibration()
        {
            var context = NewContext();
            var points = new[] { (0.5, 210.0), (1.0, 200.0), (2.0, 190.0) };

            await CalibrationController(context).ApplyRoomCalibration(Warehouse, Points(points));
            var inForce = InForce(await CalibrationController(context).GetCalibration(Warehouse));

            var expected = RfidDistanceCalculator.Fit(points);
            inForce.IsRoomCalibration.Should().BeTrue();
            inForce.RoomId.Should().Be(Warehouse);
            inForce.AppliedAt.Should().NotBeNull();
            inForce.ReferenceRssi.Should().Be(expected.ReferenceRssi);
            inForce.PathLossExponent.Should().Be(expected.PathLoss);
            inForce.Points.Should().HaveCount(3);
        }

        [Fact]
        public async Task Get_ForARoomNeverCalibrated_FallsBackToTheBuiltInTable()
        {
            var context = NewContext();

            var inForce = InForce(await CalibrationController(context).GetCalibration(Office));

            inForce.IsRoomCalibration.Should().BeFalse();
            inForce.AppliedAt.Should().BeNull();
            inForce.PathLossExponent.Should().Be(RfidDistanceCalculator.PathLoss);
        }

        [Fact]
        public async Task Apply_OneRoom_LeavesTheOthersOnTheBuiltInTable()
        {
            var context = NewContext();

            await CalibrationController(context).ApplyRoomCalibration(Warehouse, Points((1.0, 200), (2.0, 190)));
            var office = InForce(await CalibrationController(context).GetCalibration(Office));

            office.IsRoomCalibration.Should().BeFalse();
        }

        [Fact]
        public async Task Apply_Again_UsesTheNewOneAndKeepsTheEarlierInTheHistory()
        {
            var context = NewContext();

            await CalibrationController(context).ApplyRoomCalibration(Warehouse, Points((1.0, 200), (2.0, 190)));
            await CalibrationController(context).ApplyRoomCalibration(Warehouse, Points((0.5, 205), (1.0, 199), (1.5, 195)));

            var inForce = InForce(await CalibrationController(context).GetCalibration(Warehouse));
            inForce.Points.Select(p => p.MeasuredDistance).Should().Equal(0.5, 1.0, 1.5);

            context.RoomCalibrations.Should().HaveCount(2);
            context.RoomCalibrationPoints.Should().HaveCount(5, "the earlier points are history, not garbage");
            context.RoomCalibrations.Count(c => c.DeactivatedAt == null).Should().Be(1);
        }

        [Fact]
        public async Task History_ListsEveryCalibrationNewestFirst_WithWhenEachWasInForce()
        {
            var context = NewContext();
            var first = Points((1.0, 200), (2.0, 190));
            first.Notes = "TX 17 dBm, handheld";

            await CalibrationController(context).ApplyRoomCalibration(Warehouse, first);
            await CalibrationController(context).ApplyRoomCalibration(Warehouse, Points((0.5, 205), (1.0, 199), (1.5, 195)));

            var history = ((OkObjectResult)await CalibrationController(context).GetRoomCalibrationHistory(Warehouse))
                .Value.Should().BeAssignableTo<IEnumerable<CalibrationInForceDto>>().Subject.ToList();

            history.Should().HaveCount(2);
            history[0].IsActive.Should().BeTrue();
            history[0].DeactivatedAt.Should().BeNull();
            history[1].IsActive.Should().BeFalse();
            history[1].Notes.Should().Be("TX 17 dBm, handheld");
            history[1].DeactivatedAt.Should().Be(history[0].AppliedAt, "one calibration ends where the next begins");
        }

        [Fact]
        public async Task Reapply_PutsAnEarlierCalibrationBackInForce_AsANewEntry()
        {
            var context = NewContext();
            var first = InForce(await CalibrationController(context).ApplyRoomCalibration(Warehouse, Points((1.0, 200), (2.0, 190))));
            await CalibrationController(context).ApplyRoomCalibration(Warehouse, Points((0.5, 205), (1.0, 199), (1.5, 195)));

            var reapplied = InForce(await CalibrationController(context).ReapplyRoomCalibration(Warehouse, first.CalibrationId!.Value));

            reapplied.CalibrationId.Should().NotBe(first.CalibrationId);
            reapplied.IsActive.Should().BeTrue();
            reapplied.Notes.Should().Contain($"#{first.CalibrationId}");
            reapplied.Points.Select(p => p.MeasuredDistance).Should().Equal(1.0, 2.0);
            context.RoomCalibrations.Should().HaveCount(3);
        }

        [Fact]
        public async Task Reapply_ACalibrationOfAnotherRoom_ReturnsNotFound()
        {
            var context = NewContext();
            var office = InForce(await CalibrationController(context).ApplyRoomCalibration(Office, Points((1.0, 200), (2.0, 190))));

            var result = await CalibrationController(context).ReapplyRoomCalibration(Warehouse, office.CalibrationId!.Value);

            result.Should().BeOfType<NotFoundObjectResult>();
        }

        [Fact]
        public async Task Reset_PutsTheRoomBackOnTheBuiltInTable_ButKeepsItsHistory()
        {
            var context = NewContext();
            await CalibrationController(context).ApplyRoomCalibration(Warehouse, Points((1.0, 200), (2.0, 190)));

            var afterReset = InForce(await CalibrationController(context).ResetRoomCalibration(Warehouse));

            afterReset.IsRoomCalibration.Should().BeFalse();
            InForce(await CalibrationController(context).GetCalibration(Warehouse)).IsRoomCalibration.Should().BeFalse();
            context.RoomCalibrations.Should().ContainSingle().Which.DeactivatedAt.Should().NotBeNull();
            context.RoomCalibrationPoints.Should().HaveCount(2);
        }

        // ── Refusals ───────────────────────────────────────────────────────────

        [Fact]
        public async Task Apply_PointsWhereTheSignalDoesNotWeaken_IsRefused()
        {
            // Fitting these is allowed - it is how a bad session is diagnosed - but applying them
            // would make every distance in the room NaN.
            var context = NewContext();

            var result = await CalibrationController(context).ApplyRoomCalibration(Warehouse, Points((1.0, 190), (2.0, 200)));

            result.Should().BeOfType<BadRequestObjectResult>();
            context.RoomCalibrations.Should().BeEmpty();
        }

        [Fact]
        public async Task Apply_WithASinglePoint_IsRefused()
        {
            var context = NewContext();

            var result = await CalibrationController(context).ApplyRoomCalibration(Warehouse, Points((1.0, 200)));

            result.Should().BeOfType<BadRequestObjectResult>();
        }

        [Fact]
        public async Task Apply_ToARoomThatDoesNotExist_ReturnsNotFound()
        {
            var context = NewContext();

            var result = await CalibrationController(context).ApplyRoomCalibration(Guid.NewGuid(), Points((1.0, 200), (2.0, 190)));

            result.Should().BeOfType<NotFoundObjectResult>();
        }

        [Fact]
        public async Task Get_ForARoomThatDoesNotExist_ReturnsNotFound()
        {
            var context = NewContext();

            var result = await CalibrationController(context).GetCalibration(Guid.NewGuid());

            result.Should().BeOfType<NotFoundObjectResult>();
        }

        // ── The calibration actually steering a scan ─────────────────────────

        [Fact]
        public void Aggregate_WithARoomCalibration_EstimatesDistancesWithIt()
        {
            var logs = Enumerable.Range(0, 5)
                .Select(_ => new Log { TagEPC = "EPC_A", RSSI = 200, IPAddress = "", Timestamp = DateTime.Now })
                .ToList();
            var room = RfidDistanceCalculator.Fit(new[] { (1.0, 200.0), (2.0, 190.0) });

            var reading = TagReadingAnalyzer.Aggregate(logs, room).Single();

            reading.EstimatedDistance.Should().BeApproximately(1.0, 1e-9);
        }

        [Fact]
        public async Task Match_InACalibratedRoom_UsesThatRoomsCalibration()
        {
            // The tag reads at the level the built-in table puts at 2 m, but this room's own
            // measurements put that level at 1 m - where the laser says the box is. Only the room
            // calibration can make the match.
            var context = NewContext();
            var rssi = (int)Math.Round(
                RfidDistanceCalculator.ReferenceRssi - 10 * RfidDistanceCalculator.PathLoss * Math.Log10(2.0));

            for (var i = 0; i < 6; i++)
            {
                context.Logs.Add(new Log
                {
                    TagEPC = "EPC_BOX",
                    RSSI = rssi,
                    IPAddress = "127.0.0.1",
                    Angle = 0,
                    Timestamp = DateTime.Now
                });
            }
            await context.SaveChangesAsync();

            await CalibrationController(context).ApplyRoomCalibration(Warehouse, Points((1.0, rssi), (2.0, rssi - 10)));

            var request = new TagMatchResource { LaserDistance = 1.0, WindowSeconds = 60 };

            var withoutRoom = (TagMatchDto)((OkObjectResult)await ReadingController(context).MatchByLaser(request)).Value!;
            request.RoomId = Warehouse;
            var inRoom = (TagMatchDto)((OkObjectResult)await ReadingController(context).MatchByLaser(request)).Value!;

            withoutRoom.Match.Should().BeNull("the built-in table puts the tag a metre off the laser reading");
            inRoom.Match.Should().NotBeNull();
            inRoom.Match!.Epc.Should().Be("EPC_BOX");
            inRoom.Match.EstimatedDistance.Should().BeApproximately(1.0, 1e-9);
        }
    }
}
