using _3DTrackingProducts.Api.Dtos;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Utils;
using FluentAssertions;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace _3DTrackingProductsTests.Services
{
    public class TagReadingAnalyzerTests
    {
        private static Log TagLog(string epc, int rssi, DateTime? timestamp = null) => new Log
        {
            TagEPC = epc,
            RSSI = rssi,
            IPAddress = "127.0.0.1",
            Angle = 0,
            Timestamp = timestamp ?? DateTime.Now
        };

        private static Log ControlTagLog(string epc, int rssi, DateTime? timestamp = null) => new Log
        {
            ControlTagEPC = epc,
            RSSI = rssi,
            IPAddress = "127.0.0.1",
            Angle = 0,
            Timestamp = timestamp ?? DateTime.Now
        };

        private static TagReadingDto Reading(string epc, double estimatedDistance, int readCount = 10, double medianRssi = 190)
            => new TagReadingDto
            {
                Epc = epc,
                ReadCount = readCount,
                MedianRssi = medianRssi,
                MaxRssi = medianRssi,
                LastSeen = DateTime.Now,
                EstimatedDistance = estimatedDistance
            };

        [Fact]
        public void Aggregate_CollapsesLogsIntoOneEntryPerEpc()
        {
            var logs = new List<Log>
            {
                TagLog("AAA", 190), TagLog("AAA", 191), TagLog("AAA", 189),
                TagLog("BBB", 170)
            };

            var readings = TagReadingAnalyzer.Aggregate(logs);

            readings.Should().HaveCount(2);
            readings.Single(r => r.Epc == "AAA").ReadCount.Should().Be(3);
            readings.Single(r => r.Epc == "BBB").ReadCount.Should().Be(1);
        }

        [Fact]
        public void Aggregate_FlagsControlTagsSeparatelyFromProductTags()
        {
            var logs = new List<Log> { ControlTagLog("CTRL", 195), TagLog("PROD", 190) };

            var readings = TagReadingAnalyzer.Aggregate(logs);

            readings.Single(r => r.Epc == "CTRL").IsControlTag.Should().BeTrue();
            readings.Single(r => r.Epc == "PROD").IsControlTag.Should().BeFalse();
        }

        [Fact]
        public void Aggregate_UsesMedianRssi_SoASingleSpikeDoesNotDominate()
        {
            var logs = new List<Log>
            {
                TagLog("AAA", 190), TagLog("AAA", 190), TagLog("AAA", 191), TagLog("AAA", 250)
            };

            var reading = TagReadingAnalyzer.Aggregate(logs).Single();

            reading.MedianRssi.Should().Be(190.5);
            reading.MaxRssi.Should().Be(250);
        }

        [Fact]
        public void Aggregate_IgnoresLogsWithNoEpc()
        {
            var logs = new List<Log> { TagLog("AAA", 190), new Log { RSSI = 100, IPAddress = "127.0.0.1" } };

            TagReadingAnalyzer.Aggregate(logs).Should().ContainSingle();
        }

        [Fact]
        public void RankByStrength_OrdersByMedianRssiDescending()
        {
            var readings = new List<TagReadingDto>
            {
                Reading("WEAK", 3.0, medianRssi: 170),
                Reading("STRONG", 1.0, medianRssi: 198),
                Reading("MID", 2.0, medianRssi: 185)
            };

            var ranked = TagReadingAnalyzer.RankByStrength(readings);

            ranked.Select(r => r.Epc).Should().ContainInOrder("STRONG", "MID", "WEAK");
        }

        [Fact]
        public void RankByStrength_DropsTagsBelowMinimumReadCount()
        {
            var readings = new List<TagReadingDto>
            {
                Reading("NOISE", 1.0, readCount: 1, medianRssi: 199),
                Reading("REAL", 2.0, readCount: 10, medianRssi: 185)
            };

            var ranked = TagReadingAnalyzer.RankByStrength(readings, minimumReadCount: 3);

            ranked.Should().ContainSingle().Which.Epc.Should().Be("REAL");
        }

        [Fact]
        public void RankByStrength_BreaksSignalTiesByMostRecentRead()
        {
            var older = Reading("OLD", 1.0, medianRssi: 190);
            older.LastSeen = DateTime.Now.AddSeconds(-30);
            var newer = Reading("NEW", 1.0, medianRssi: 190);

            var ranked = TagReadingAnalyzer.RankByStrength(new List<TagReadingDto> { older, newer });

            ranked.First().Epc.Should().Be("NEW");
        }

        [Fact]
        public void MatchByLaserDistance_PicksCandidateClosestToTheLaserReading()
        {
            var readings = new List<TagReadingDto>
            {
                Reading("FAR", 3.0),
                Reading("TARGET", 1.55),
                Reading("NEAR", 0.8)
            };

            var match = TagReadingAnalyzer.MatchByLaserDistance(readings, laserDistance: 1.5);

            match.Match!.Epc.Should().Be("TARGET");
            match.DistanceError.Should().BeApproximately(0.05, 0.001);
        }

        [Fact]
        public void MatchByLaserDistance_PrefersLaserAgreementOverRawSignalStrength()
        {
            // The loudest tag is a reflection sitting a metre away from where the laser is pointed.
            var readings = new List<TagReadingDto>
            {
                Reading("LOUD_BUT_WRONG", 0.5, medianRssi: 199),
                Reading("QUIET_BUT_RIGHT", 2.0, medianRssi: 178)
            };

            var match = TagReadingAnalyzer.MatchByLaserDistance(readings, laserDistance: 2.0);

            match.Match!.Epc.Should().Be("QUIET_BUT_RIGHT");
        }

        [Fact]
        public void MatchByLaserDistance_ReturnsNoMatch_WhenEveryCandidateIsOutsideTolerance()
        {
            var readings = new List<TagReadingDto> { Reading("FAR", 5.0), Reading("FARTHER", 6.0) };

            var match = TagReadingAnalyzer.MatchByLaserDistance(readings, laserDistance: 1.0, toleranceMeters: 0.75);

            match.Match.Should().BeNull();
            match.Candidates.Should().HaveCount(2, "the caller still needs to see what was heard");
        }

        [Fact]
        public void MatchByLaserDistance_ReportsHighConfidence_WhenTheWinnerIsUnambiguous()
        {
            var readings = new List<TagReadingDto> { Reading("TARGET", 1.5), Reading("OTHER", 4.0) };

            var match = TagReadingAnalyzer.MatchByLaserDistance(readings, laserDistance: 1.5);

            match.Confidence.Should().Be(1.0, "the only candidate within tolerance is a perfect fit");
        }

        [Fact]
        public void MatchByLaserDistance_ReportsLowConfidence_WhenTwoCandidatesAreNearlyTied()
        {
            var readings = new List<TagReadingDto> { Reading("A", 1.50), Reading("B", 1.52) };

            var match = TagReadingAnalyzer.MatchByLaserDistance(readings, laserDistance: 1.51);

            match.Match.Should().NotBeNull();
            match.Confidence.Should().BeLessThan(0.3, "a near tie must be surfaced, not silently accepted");
        }

        [Fact]
        public void MatchByLaserDistance_IgnoresTagsBelowMinimumReadCount()
        {
            var readings = new List<TagReadingDto>
            {
                Reading("NOISE", 1.5, readCount: 1),
                Reading("REAL", 1.8, readCount: 10)
            };

            var match = TagReadingAnalyzer.MatchByLaserDistance(readings, laserDistance: 1.5, minimumReadCount: 3);

            match.Match!.Epc.Should().Be("REAL");
        }

        [Fact]
        public void MatchByLaserDistance_OnEmptyInput_ReturnsNoMatchWithoutThrowing()
        {
            var match = TagReadingAnalyzer.MatchByLaserDistance(new List<TagReadingDto>(), laserDistance: 1.5);

            match.Match.Should().BeNull();
            match.Candidates.Should().BeEmpty();
        }

        [Fact]
        public void EndToEnd_LogsToMatch_IdentifiesTheTagAtTheLaserDistance()
        {
            // RSSI is derived from whatever calibration is currently live rather than hardcoded, so
            // recalibrating (a normal, frequent event on this project) can't break this test - only
            // the *relationship* (a tag actually at 1.5 m should out-match one at 2 m) is under test.
            double RssiAt(double distance) =>
                RfidDistanceCalculator.ReferenceRssi - 10 * RfidDistanceCalculator.PathLoss * Math.Log10(distance);

            int near = (int)Math.Round(RssiAt(1.5));
            int far = (int)Math.Round(RssiAt(2.0));

            var logs = new List<Log>
            {
                TagLog("AT_1_5M", near), TagLog("AT_1_5M", near + 1), TagLog("AT_1_5M", near),
                TagLog("AT_2M", far - 1), TagLog("AT_2M", far), TagLog("AT_2M", far - 1)
            };

            var readings = TagReadingAnalyzer.Aggregate(logs);
            var match = TagReadingAnalyzer.MatchByLaserDistance(readings, laserDistance: 1.5);

            match.Match!.Epc.Should().Be("AT_1_5M");
        }
    }
}
