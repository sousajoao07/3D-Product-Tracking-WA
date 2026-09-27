using System;
using System.IO;
using System.Linq;
using _3DTrackingProducts.Analysis;
using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Utils;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace _3DTrackingProductsTests.Services
{
    /// <summary>
    /// The field-test analysis tool, exercised against an in-memory database that stands in for the
    /// data a real session leaves behind: reader logs plus completed scans.
    /// </summary>
    public class FieldAnalysisTests : IDisposable
    {
        private readonly string _outDir =
            Path.Combine(Path.GetTempPath(), "field-analysis-tests-" + Guid.NewGuid().ToString("N"));

        public void Dispose()
        {
            if (Directory.Exists(_outDir)) Directory.Delete(_outDir, recursive: true);
        }

        private static ApplicationDbContext NewContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            var context = new ApplicationDbContext(options);
            context.Database.EnsureCreated();
            return context;
        }

        /// <summary>
        /// One scan where the decoy tag is heard louder than the real one (a reflection), so ranking
        /// by RSSI alone picks it — and the laser distance pulls the answer back to the real tag.
        /// </summary>
        private static ApplicationDbContext SeedRescueScenario(DateTime scanAt)
        {
            var context = NewContext();
            var roomId = Guid.NewGuid();

            context.Rooms.Add(new Room { id = roomId, Name = "Office", Width = 4, Length = 4 });
            context.Categories.Add(new Category { Id = 1, Name = "Box" });
            context.Tags.Add(new Tag { EPC = "EPC_CORRECT", CategoryId = 1 });
            context.Tags.Add(new Tag { EPC = "EPC_DECOY", CategoryId = 1 });
            context.ControlTags.Add(new ControlTag { EPC = "EPC_CONTROL_A1", Description = "floor", RoomId = roomId });
            context.Racks.Add(new Rack { Id = 1, Name = "Rack 1", Lines = 2, Columns = 2, RoomId = roomId, PositionX = 1, PositionY = 1 });
            context.RackPositions.Add(new RackPosition { Id = 1, Line = 1, Column = 1, RackId = 1, EPC = "EPC_CONTROL_A1", Distance = 0.4f });

            // control tag heard while the operator aimed at the floor
            for (var i = 12; i >= 10; i--)
                context.Logs.Add(Read(controlEpc: "EPC_CONTROL_A1", rssi: 205, at: scanAt.AddSeconds(-i)));

            // RSSI is derived from whatever calibration is currently live rather than hardcoded, so
            // recalibrating (a normal, frequent event on this project) can't break this scenario: the
            // decoy is built to read louder (as if it were 0.5 m away) than the real tag (built to
            // read at a level implying ~1.4 m, matching the laser distance recorded below).
            double RssiAt(double distance) =>
                RfidDistanceCalculator.ReferenceRssi - 10 * RfidDistanceCalculator.PathLoss * Math.Log10(distance);

            int correctRssi = (int)Math.Round(RssiAt(1.4));
            int decoyRssi = (int)Math.Round(RssiAt(0.5));

            for (var i = 5; i >= 1; i--)
            {
                context.Logs.Add(Read(tagEpc: "EPC_CORRECT", rssi: correctRssi, at: scanAt.AddSeconds(-i)));
                context.Logs.Add(Read(tagEpc: "EPC_DECOY", rssi: decoyRssi, at: scanAt.AddSeconds(-i)));
            }

            context.RackPositionsTags.Add(new RackPositionTag
            {
                Id = 1,
                RackPositionId = 1,
                TagEpc = "EPC_CORRECT",
                Distance = 1.4f,
                Created = scanAt
            });

            context.SaveChanges();
            return context;
        }

        private static Log Read(DateTime at, int rssi, string? tagEpc = null, string? controlEpc = null) => new Log
        {
            TagEPC = tagEpc,
            ControlTagEPC = controlEpc,
            RSSI = rssi,
            Angle = 0,
            IPAddress = "",
            Timestamp = at
        };

        private string TruthFile(params (string control, string expected)[] rows)
        {
            var path = Path.Combine(_outDir, "truth.csv");
            Directory.CreateDirectory(_outDir);
            File.WriteAllLines(path,
                new[] { "controlTagEpc,expectedTagEpc" }
                    .Concat(rows.Select(r => $"{r.control},{r.expected}")));
            return path;
        }

        [Fact]
        public void Run_WritesEveryOutputFile()
        {
            using var context = SeedRescueScenario(DateTime.Now.AddMinutes(-1));
            var opts = Options.Parse(new[] { "--out", _outDir });

            var exit = FieldAnalysis.Run(context, opts, TextWriter.Null);

            exit.Should().Be(0);
            foreach (var name in new[] { "scans.csv", "candidates.csv", "param-sweep.csv", "calibration.csv", "summary.md" })
                File.Exists(Path.Combine(_outDir, name)).Should().BeTrue($"{name} should have been written");
        }

        [Fact]
        public void Run_ScoresRssiOnlyWrongAndTheLaserFusedMatchRight()
        {
            using var context = SeedRescueScenario(DateTime.Now.AddMinutes(-1));
            var opts = Options.Parse(new[]
            {
                "--out", _outDir,
                "--truth", TruthFile(("EPC_CONTROL_A1", "EPC_CORRECT"))
            });

            var writer = new StringWriter();
            FieldAnalysis.Run(context, opts, writer);
            var summary = writer.ToString();

            summary.Should().Contain("RSSI ranking only | 0.0% (0/1)");
            summary.Should().Contain("100.0% (1/1)");
            summary.Should().Contain("Laser **fixed** an RSSI-only mistake in **1**");

            var scans = File.ReadAllLines(Path.Combine(_outDir, "scans.csv"));
            scans.Should().HaveCount(2); // header + one scan
            var row = scans[1].Split(',');
            // columns: ... rssiOnlyEpc, rssiOnlyCorrect, fusedEpc, fusedCorrect, ...
            row.Should().Contain("EPC_DECOY");   // what RSSI alone picked
            row.Should().Contain("EPC_CORRECT"); // what the fused match picked
        }

        [Fact]
        public void Run_ReplaysEachScanWithTheCalibrationOfItsRoom()
        {
            // The same scene, but the room has its own calibration that puts the decoy's (louder)
            // level at 1.4 m, where the laser measured. Replayed with that room's calibration, the
            // fused match must follow it to the decoy - proof the room calibration is what was used.
            var scanAt = DateTime.Now.AddMinutes(-1);
            using var context = SeedRescueScenario(scanAt);
            var room = context.Rooms.Single();
            var decoyRssi = context.Logs.First(l => l.TagEPC == "EPC_DECOY").RSSI;

            context.RoomCalibrations.Add(new RoomCalibration
            {
                RoomId = room.id,
                AppliedAt = scanAt.AddHours(-1),
                Points =
                {
                    new RoomCalibrationPoint { Distance = 1.4, Rssi = decoyRssi },
                    new RoomCalibrationPoint { Distance = 3.0, Rssi = decoyRssi - 10 }
                }
            });
            context.SaveChanges();

            FieldAnalysis.Run(context, Options.Parse(new[] { "--out", _outDir }), TextWriter.Null);

            var scans = File.ReadAllLines(Path.Combine(_outDir, "scans.csv"));
            var fusedColumn = Array.IndexOf(scans[0].Split(','), "fusedEpc");
            fusedColumn.Should().BeGreaterThan(-1);
            scans[1].Split(',')[fusedColumn].Should().Be("EPC_DECOY");
            scans[1].Split(',')[Array.IndexOf(scans[0].Split(','), "calibration")].Should().StartWith("room:Office#");

            var calibration = File.ReadAllText(Path.Combine(_outDir, "calibration.csv"));
            calibration.Should().Contain("room:Office");
            calibration.Should().Contain("built-in");
        }

        [Fact]
        public void Run_UsesTheCalibrationInForceAtTheTimeOfTheScan_NotOneAppliedLater()
        {
            // The same room calibration as above, but applied after the scan: the scan ran on the
            // built-in table, so that is what it must be replayed with.
            var scanAt = DateTime.Now.AddMinutes(-1);
            using var context = SeedRescueScenario(scanAt);
            var room = context.Rooms.Single();
            var decoyRssi = context.Logs.First(l => l.TagEPC == "EPC_DECOY").RSSI;

            context.RoomCalibrations.Add(new RoomCalibration
            {
                RoomId = room.id,
                AppliedAt = scanAt.AddSeconds(30),
                Points =
                {
                    new RoomCalibrationPoint { Distance = 1.4, Rssi = decoyRssi },
                    new RoomCalibrationPoint { Distance = 3.0, Rssi = decoyRssi - 10 }
                }
            });
            context.SaveChanges();

            FieldAnalysis.Run(context, Options.Parse(new[] { "--out", _outDir }), TextWriter.Null);

            var scans = File.ReadAllLines(Path.Combine(_outDir, "scans.csv"));
            var header = scans[0].Split(',');
            var row = scans[1].Split(',');
            row[Array.IndexOf(header, "fusedEpc")].Should().Be("EPC_CORRECT");
            row[Array.IndexOf(header, "calibration")].Should().Be("built-in");
        }

        [Fact]
        public void Run_WithoutTruth_FallsBackToTheStoredEpcAndWarns()
        {
            using var context = SeedRescueScenario(DateTime.Now.AddMinutes(-1));
            var opts = Options.Parse(new[] { "--out", _outDir });

            var writer = new StringWriter();
            FieldAnalysis.Run(context, opts, writer);

            writer.ToString().Should().Contain("no --truth file");
            // stored EPC is EPC_CORRECT, and the fused match also lands there
            writer.ToString().Should().Contain("RSSI + laser");
        }

        [Fact]
        public void Run_MakeTruthTemplate_ListsEverySlot()
        {
            using var context = SeedRescueScenario(DateTime.Now.AddMinutes(-1));
            var opts = Options.Parse(new[] { "--out", _outDir, "--make-truth-template" });

            var exit = FieldAnalysis.Run(context, opts, TextWriter.Null);

            exit.Should().Be(0);
            var template = File.ReadAllLines(Path.Combine(_outDir, "truth-template.csv"));
            template[0].Should().Be("controlTagEpc,expectedTagEpc,rack,line,column");
            template.Should().Contain(l => l.StartsWith("EPC_CONTROL_A1,"));
        }

        [Fact]
        public void Run_ParamSweep_CoversTheToleranceAndMinReadsGrid()
        {
            using var context = SeedRescueScenario(DateTime.Now.AddMinutes(-1));
            var opts = Options.Parse(new[] { "--out", _outDir });

            FieldAnalysis.Run(context, opts, TextWriter.Null);

            var sweep = File.ReadAllLines(Path.Combine(_outDir, "param-sweep.csv"));
            sweep[0].Should().Be("toleranceM,minReads,scans,fusedAccuracy,matchRate,meanConfidence");
            sweep.Should().HaveCount(1 + 9 * 4); // header + 9 tolerances x 4 min-read values
        }

        [Fact]
        public void Run_OnAnEmptyDatabase_ReportsNothingToDo()
        {
            using var context = NewContext();
            var opts = Options.Parse(new[] { "--out", _outDir });

            var exit = FieldAnalysis.Run(context, opts, TextWriter.Null);

            exit.Should().Be(1);
        }
    }
}
