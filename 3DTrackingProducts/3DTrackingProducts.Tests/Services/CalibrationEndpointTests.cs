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
    /// The recalibration workflow: measure what the antenna hears at known distances, then fit the
    /// model to those measurements.
    /// </summary>
    public class CalibrationEndpointTests
    {
        private const string TagEpc = "EPC_CALIBRATION";

        private static ApplicationDbContext NewContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            var context = new ApplicationDbContext(options);
            context.Database.EnsureCreated();
            return context;
        }

        private static RFIDDistanceCalculatorController NewController(ApplicationDbContext context) =>
            new RFIDDistanceCalculatorController(new UnitOfWork(context));

        private static async Task AddReads(ApplicationDbContext context, params int[] rssis)
        {
            foreach (var rssi in rssis)
            {
                context.Logs.Add(new Log
                {
                    TagEPC = TagEpc,
                    RSSI = rssi,
                    IPAddress = "127.0.0.1",
                    Angle = 0,
                    Timestamp = DateTime.Now
                });
            }

            await context.SaveChangesAsync();
        }

        private static CalibrationFitResource Points(params (double Distance, double Rssi)[] points) =>
            new CalibrationFitResource
            {
                Points = points.Select(p => new CalibrationPointResource { Distance = p.Distance, Rssi = p.Rssi }).ToList()
            };

        private static CalibrationFitDto FitOf(IActionResult result) =>
            (CalibrationFitDto)result.Should().BeOfType<OkObjectResult>().Subject.Value!;

        // ── Capture ────────────────────────────────────────────────────────────

        [Fact]
        public async Task Capture_ReportsTheMedianRssiForTheTagAtAKnownDistance()
        {
            var context = NewContext();
            await AddReads(context, 200, 201, 202, 201, 200, 201, 200, 202, 201, 201, 200, 202);

            var result = await NewController(context).CaptureCalibrationPoint(
                new CalibrationCaptureResource { Distance = 1.0, WindowSeconds = 60 });

            var capture = (CalibrationCaptureDto)result.Should().BeOfType<OkObjectResult>().Subject.Value!;
            capture.Epc.Should().Be(TagEpc);
            capture.Distance.Should().Be(1.0);
            capture.Rssi.Should().Be(201);
            capture.ReadCount.Should().Be(12);
            capture.Warning.Should().BeNull("twelve steady reads make a usable point");
        }

        [Fact]
        public async Task Capture_WarnsWhenTooFewReadsBackThePoint()
        {
            var context = NewContext();
            await AddReads(context, 200, 201, 199);

            var result = await NewController(context).CaptureCalibrationPoint(
                new CalibrationCaptureResource { Distance = 1.0, WindowSeconds = 60 });

            var capture = (CalibrationCaptureDto)((OkObjectResult)result).Value!;
            capture.Warning.Should().Contain("reads");
        }

        [Fact]
        public async Task Capture_WarnsWhenTheSignalWasTooUnsteadyToTrust()
        {
            var context = NewContext();
            await AddReads(context, 180, 200, 185, 210, 190, 205, 195, 178, 212, 188, 202, 199);

            var result = await NewController(context).CaptureCalibrationPoint(
                new CalibrationCaptureResource { Distance = 1.0, WindowSeconds = 60 });

            var capture = (CalibrationCaptureDto)((OkObjectResult)result).Value!;
            capture.Warning.Should().Contain("steady");
        }

        [Fact]
        public async Task Capture_WhenNothingWasHeard_ReturnsNotFound()
        {
            var context = NewContext();

            var result = await NewController(context).CaptureCalibrationPoint(
                new CalibrationCaptureResource { Distance = 1.0, WindowSeconds = 60 });

            result.Should().BeOfType<NotFoundObjectResult>();
        }

        [Fact]
        public async Task Capture_WithoutAnEpc_TakesTheStrongestTag()
        {
            var context = NewContext();
            await AddReads(context, 200, 201, 200);
            context.Logs.Add(new Log { TagEPC = "EPC_FURTHER_AWAY", RSSI = 150, IPAddress = "127.0.0.1", Angle = 0 });
            await context.SaveChangesAsync();

            var result = await NewController(context).CaptureCalibrationPoint(
                new CalibrationCaptureResource { Distance = 1.0, WindowSeconds = 60 });

            ((CalibrationCaptureDto)((OkObjectResult)result).Value!).Epc.Should().Be(TagEpc);
        }

        [Fact]
        public async Task Capture_WithANonPositiveDistance_ReturnsBadRequest()
        {
            var context = NewContext();

            var result = await NewController(context).CaptureCalibrationPoint(
                new CalibrationCaptureResource { Distance = 0, WindowSeconds = 60 });

            result.Should().BeOfType<BadRequestObjectResult>();
        }

        // ── Fit ────────────────────────────────────────────────────────────────

        [Fact]
        public void Fit_OnCleanMeasurements_ReportsAGoodFit()
        {
            var context = NewContext();
            // Points generated from a real curve, so the fit should recover it almost exactly.
            var points = new[] { 0.5, 1.0, 1.5, 2.0, 3.0 }
                .Select(d => (Distance: d, Rssi: 199.0 - 10 * 5.0 * Math.Log10(d)))
                .ToArray();

            var fit = FitOf(NewController(context).FitCalibration(Points(points)));

            fit.PathLossExponent.Should().BeApproximately(5.0, 0.01);
            fit.ReferenceRssi.Should().BeApproximately(199.0, 0.01);
            fit.WorstErrorPercent.Should().BeLessThan(1);
            fit.Verdict.Should().Contain("Good");
        }

        [Fact]
        public void Fit_OnIncoherentMeasurements_SaysSoRatherThanHandingBackAConfidentNumber()
        {
            var context = NewContext();

            // A tag that reads almost as strongly at 2 m as at 1 m does not follow one curve.
            var fit = FitOf(NewController(context).FitCalibration(
                Points((1.0, 198), (1.5, 150), (2.0, 197))));

            fit.Verdict.Should().Contain("Poor");
        }

        [Fact]
        public void Fit_ReturnsASnippetThatCanBePastedIntoTheCalculator()
        {
            var context = NewContext();

            var fit = FitOf(NewController(context).FitCalibration(
                Points((1.0, 198.5), (2.0, 186.4))));

            fit.CalibrationPointsSnippet.Should().Contain("CalibrationPoints");
            fit.CalibrationPointsSnippet.Should().Contain("(1, 198.5)");
            fit.CalibrationPointsSnippet.Should().Contain("(2, 186.4)");
        }

        [Fact]
        public void Fit_UsesTheSameMathAsTheRuntime_SoCalibratingPredictsRealBehaviour()
        {
            var context = NewContext();
            var points = new[] { (1.0, 198.5), (1.5, 191.2), (2.0, 186.4) };

            var fit = FitOf(NewController(context).FitCalibration(Points(points)));
            var direct = RfidDistanceCalculator.Fit(points);

            fit.PathLossExponent.Should().Be(direct.PathLoss);
            fit.ReferenceRssi.Should().Be(direct.ReferenceRssi);
        }

        [Fact]
        public void Fit_WithASinglePoint_ReturnsBadRequest()
        {
            var context = NewContext();

            var result = NewController(context).FitCalibration(Points((1.0, 198.5)));

            result.Should().BeOfType<BadRequestObjectResult>();
        }

        [Fact]
        public void Fit_WithEveryPointAtTheSameDistance_ReturnsBadRequest()
        {
            var context = NewContext();

            var result = NewController(context).FitCalibration(Points((1.0, 198.0), (1.0, 199.0)));

            result.Should().BeOfType<BadRequestObjectResult>();
        }

        [Fact]
        public async Task GetCalibration_ReportsWhatTheSystemIsCurrentlyUsing()
        {
            var context = NewContext();

            var fit = FitOf(await NewController(context).GetCalibration());

            fit.PathLossExponent.Should().Be(RfidDistanceCalculator.PathLoss);
            fit.Points.Should().HaveCount(RfidDistanceCalculator.CalibrationPoints.Length);
        }
    }
}
