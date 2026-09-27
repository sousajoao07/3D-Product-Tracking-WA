using System.Globalization;
using System.Text;
using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Api.Dtos;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Utils;
using Microsoft.EntityFrameworkCore;

namespace _3DTrackingProducts.Analysis;

/// <summary>
/// Reconstructs the identification analysis from the logs and completed scans left by a field
/// session. Takes any <see cref="ApplicationDbContext"/> (SQL Server in the tool, in-memory in the
/// tests), writes the CSVs and returns the summary as a process exit code.
/// </summary>
public static class FieldAnalysis
{
    private static readonly double[] ToleranceGrid = { 0.4, 0.5, 0.6, 0.75, 1.0, 1.25, 1.5, 2.0, 3.0 };
    private static readonly int[] MinReadsGrid = { 1, 2, 3, 5 };

    public static int Run(ApplicationDbContext db, Options opts, TextWriter log)
    {
        // Deterministic output regardless of the machine's locale: '.' as the decimal separator
        // everywhere, so the markdown table and the CSVs agree.
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        Directory.CreateDirectory(opts.OutDir);

        var slots = db.RackPositions
            .AsNoTracking()
            .Select(rp => new SlotInfo(rp.Id, rp.EPC, rp.RackId, rp.Line, rp.Column))
            .ToList();
        var rackNames = db.Racks.AsNoTracking().ToDictionary(r => r.Id, r => r.Name);
        var rackRooms = db.Racks.AsNoTracking().ToDictionary(r => r.Id, r => r.RoomId);
        var roomNames = db.Rooms.AsNoTracking().ToDictionary(r => r.id, r => r.Name);

        // Each scan is re-run with the calibration its room was using at the moment of the scan -
        // what the API used when the scan page passed the room along. Rooms keep every calibration
        // they have had, each with the period it was in force.
        var roomCalibrations = db.RoomCalibrations
            .AsNoTracking()
            .Include(c => c.Points)
            .OrderBy(c => c.AppliedAt)
            .ToList();

        if (opts.MakeTruthTemplate)
        {
            var templatePath = Path.Combine(opts.OutDir, "truth-template.csv");
            WriteTruthTemplate(templatePath, slots, rackNames);
            log.WriteLine($"Wrote {templatePath} — fill expectedTagEpc and pass it with --truth.");
            return 0;
        }

        var truth = opts.TruthFile is null ? new Dictionary<string, string>() : ReadTruth(opts.TruthFile);
        if (truth.Count == 0)
        {
            log.WriteLine("WARNING: no --truth file. Accuracy is measured against the EPC the operator stored,");
            log.WriteLine("         which only reflects operator overrides, not whether the system was right.");
            log.WriteLine("         Run once with --make-truth-template, fill it in, then re-run with --truth.");
            log.WriteLine();
        }

        var registrations = db.RackPositionsTags
            .AsNoTracking()
            .OrderBy(rpt => rpt.Created)
            .ToList();

        if (registrations.Count == 0)
        {
            log.WriteLine("No rows in RackPositionsTags — nothing was scanned yet.");
            return 1;
        }

        var logs = db.Logs.AsNoTracking().OrderBy(l => l.Timestamp).ToList();
        var slotByRackPositionId = slots.ToDictionary(s => s.RackPositionId);

        var scans = new List<ScanResult>();
        foreach (var reg in registrations)
        {
            slotByRackPositionId.TryGetValue(reg.RackPositionId, out var slot);
            var controlTagEpc = slot?.ControlTagEpc ?? "(unknown)";
            var groundTruth =
                truth.TryGetValue(controlTagEpc, out var t) && !string.IsNullOrWhiteSpace(t)
                    ? t
                    : reg.TagEpc;
            var truthSource = truth.ContainsKey(controlTagEpc) ? "truth-file" : "stored";

            var fixedWindow = Window(logs, reg.Created, opts.WindowSeconds, opts.MaxAgeSeconds, since: null);
            var since = LastControlTagRead(logs, reg.Created, opts.MaxAgeSeconds);
            var sinceWindow = Window(logs, reg.Created, opts.WindowSeconds, opts.MaxAgeSeconds, since);

            var roomCalibration = slot is not null && rackRooms.TryGetValue(slot.RackId, out var roomId)
                ? InForceAt(roomCalibrations, roomId, reg.Created)
                : null;
            var calibration = RfidDistanceCalculator.For(roomCalibration);

            var fixedProducts = TagReadingAnalyzer.Aggregate(fixedWindow, calibration).Where(r => !r.IsControlTag).ToList();
            var sinceProducts = TagReadingAnalyzer.Aggregate(sinceWindow, calibration).Where(r => !r.IsControlTag).ToList();

            var rssiOnly = TagReadingAnalyzer.RankByStrength(fixedProducts, opts.MinReads).FirstOrDefault();
            var fused = TagReadingAnalyzer.MatchByLaserDistance(fixedProducts, reg.Distance, opts.Tolerance, opts.MinReads);
            var sinceFused = TagReadingAnalyzer.MatchByLaserDistance(sinceProducts, reg.Distance, opts.Tolerance, opts.MinReads);

            scans.Add(new ScanResult(
                Id: reg.Id,
                When: reg.Created,
                Rack: slot is null ? "?" : rackNames.GetValueOrDefault(slot.RackId, "?"),
                Line: slot?.Line ?? 0,
                Column: slot?.Column ?? 0,
                ControlTagEpc: controlTagEpc,
                GroundTruthEpc: groundTruth,
                TruthSource: truthSource,
                StoredEpc: reg.TagEpc,
                LaserDistanceM: reg.Distance,
                FixedWindowReads: fixedWindow.Count,
                SinceWindowReads: sinceWindow.Count,
                CandidateCount: fixedProducts.Count,
                RssiOnlyEpc: rssiOnly?.Epc,
                FusedEpc: fused.Match?.Epc,
                FusedConfidence: fused.Match is null ? double.NaN : fused.Confidence,
                FusedDistanceErrorM: fused.Match is null ? double.NaN : fused.DistanceError,
                SinceFusedEpc: sinceFused.Match?.Epc,
                SinceConfidence: sinceFused.Match is null ? double.NaN : sinceFused.Confidence,
                SinceDistanceErrorM: sinceFused.Match is null ? double.NaN : sinceFused.DistanceError,
                Candidates: fixedProducts,
                SinceCandidates: sinceProducts,
                Calibration: roomCalibration is null ? "built-in" : CalibrationName(roomCalibration, roomNames)));
        }

        WriteScansCsv(Path.Combine(opts.OutDir, "scans.csv"), scans);
        WriteCandidatesCsv(Path.Combine(opts.OutDir, "candidates.csv"), scans, opts, s => s.Candidates);
        WriteCandidatesCsv(Path.Combine(opts.OutDir, "candidates-since.csv"), scans, opts, s => s.SinceCandidates);
        WriteParamSweepCsv(Path.Combine(opts.OutDir, "param-sweep.csv"), scans, s => s.Candidates);
        WriteParamSweepCsv(Path.Combine(opts.OutDir, "param-sweep-since.csv"), scans, s => s.SinceCandidates);
        WriteCalibrationCsv(Path.Combine(opts.OutDir, "calibration.csv"), roomCalibrations, roomNames);
        var summary = BuildSummary(scans, opts, truth.Count > 0);
        File.WriteAllText(Path.Combine(opts.OutDir, "summary.md"), summary);

        log.WriteLine(summary);
        log.WriteLine($"CSVs and summary.md written to {Path.GetFullPath(opts.OutDir)}");
        return 0;
    }

    // ── reading window ──────────────────────────────────────────────────────────
    // Mirrors LogRepository.GetReadingWindow: candidates within maxAge of the scan, window anchored
    // to the newest of those, `since` overriding the start when given.

    internal static List<Log> Window(IReadOnlyList<Log> logs, DateTime scanAt, int windowSeconds, int maxAgeSeconds, DateTime? since)
    {
        var candidates = logs
            .Where(l => l.Timestamp >= scanAt.AddSeconds(-maxAgeSeconds) && l.Timestamp <= scanAt)
            .ToList();

        if (candidates.Count == 0)
            return candidates;

        var anchor = candidates.Max(l => l.Timestamp);
        var start = since ?? anchor.AddSeconds(-windowSeconds);
        return candidates.Where(l => l.Timestamp >= start).ToList();
    }

    internal static DateTime? LastControlTagRead(IReadOnlyList<Log> logs, DateTime scanAt, int maxAgeSeconds)
    {
        var reads = logs
            .Where(l => l.ControlTagEPC != null
                        && l.Timestamp >= scanAt.AddSeconds(-maxAgeSeconds)
                        && l.Timestamp <= scanAt)
            .Select(l => l.Timestamp)
            .ToList();

        return reads.Count == 0 ? null : reads.Max();
    }

    // ── outputs ────────────────────────────────────────────────────────────────

    private static void WriteScansCsv(string path, List<ScanResult> scans)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",",
            "id", "when", "rack", "line", "column", "controlTagEpc", "groundTruthEpc", "truthSource",
            "storedEpc", "laserDistanceM", "fixedWindowReads", "sinceWindowReads", "candidateCount",
            "rssiOnlyEpc", "rssiOnlyCorrect",
            "fusedEpc", "fusedCorrect", "fusedMatched", "fusedConfidence", "fusedDistanceErrorM",
            "sinceConfidence", "sinceDistanceErrorM",
            "sinceFusedEpc", "sinceFusedCorrect", "calibration"));

        foreach (var s in scans)
        {
            sb.AppendLine(string.Join(",",
                s.Id,
                s.When.ToString("s", CultureInfo.InvariantCulture),
                Csv(s.Rack), s.Line, s.Column,
                Csv(s.ControlTagEpc), Csv(s.GroundTruthEpc), s.TruthSource,
                Csv(s.StoredEpc), Num(s.LaserDistanceM),
                s.FixedWindowReads, s.SinceWindowReads, s.CandidateCount,
                Csv(s.RssiOnlyEpc), Bool(EpcEq(s.RssiOnlyEpc, s.GroundTruthEpc)),
                Csv(s.FusedEpc), Bool(EpcEq(s.FusedEpc, s.GroundTruthEpc)), Bool(s.FusedEpc != null),
                Num(s.FusedConfidence), Num(s.FusedDistanceErrorM),
                Num(s.SinceConfidence), Num(s.SinceDistanceErrorM),
                Csv(s.SinceFusedEpc), Bool(EpcEq(s.SinceFusedEpc, s.GroundTruthEpc)),
                Csv(s.Calibration)));
        }

        File.WriteAllText(path, sb.ToString());
    }

    private static void WriteCandidatesCsv(
        string path,
        List<ScanResult> scans,
        Options opts,
        Func<ScanResult, List<TagReadingDto>> select)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",",
            "scanId", "rank", "epc", "isGroundTruth", "medianRssi", "readCount",
            "estimatedDistanceM", "absErrorVsLaserM", "keptAsCandidate"));

        foreach (var s in scans)
        {
            var ordered = select(s)
                .OrderBy(c => Math.Abs(c.EstimatedDistance - s.LaserDistanceM))
                .ThenByDescending(c => c.MedianRssi)
                .ToList();

            for (var i = 0; i < ordered.Count; i++)
            {
                var c = ordered[i];
                sb.AppendLine(string.Join(",",
                    s.Id, i + 1, Csv(c.Epc), Bool(EpcEq(c.Epc, s.GroundTruthEpc)),
                    Num(c.MedianRssi), c.ReadCount,
                    Num(c.EstimatedDistance), Num(Math.Abs(c.EstimatedDistance - s.LaserDistanceM)),
                    Bool(c.ReadCount >= opts.MinReads)));
            }
        }

        File.WriteAllText(path, sb.ToString());
    }

    private static void WriteParamSweepCsv(
        string path,
        List<ScanResult> scans,
        Func<ScanResult, List<TagReadingDto>> select)
    {
        var analyzable = scans.Where(s => s.CandidateCount > 0).ToList();
        var sb = new StringBuilder();
        sb.AppendLine("toleranceM,minReads,scans,fusedAccuracy,matchRate,meanConfidence");

        foreach (var tol in ToleranceGrid)
        foreach (var minReads in MinReadsGrid)
        {
            int correct = 0, matched = 0;
            var confidences = new List<double>();

            foreach (var s in analyzable)
            {
                var m = TagReadingAnalyzer.MatchByLaserDistance(select(s), s.LaserDistanceM, tol, minReads);
                if (m.Match is null) continue;
                matched++;
                confidences.Add(m.Confidence);
                if (EpcEq(m.Match.Epc, s.GroundTruthEpc)) correct++;
            }

            sb.AppendLine(string.Join(",",
                Num(tol), minReads, analyzable.Count,
                Num(analyzable.Count == 0 ? 0 : (double)correct / analyzable.Count),
                Num(analyzable.Count == 0 ? 0 : (double)matched / analyzable.Count),
                Num(confidences.Count == 0 ? 0 : confidences.Average())));
        }

        File.WriteAllText(path, sb.ToString());
    }

    /// <summary>
    /// Every calibration the session could have used: the built-in table, then each room's own,
    /// past ones included. One row per measured point, tagged with the calibration it belongs to;
    /// the fitted constants, verdict and in-force period of each are in the comment lines at the top.
    /// </summary>
    private static void WriteCalibrationCsv(
        string path,
        IEnumerable<RoomCalibration> roomCalibrations,
        IReadOnlyDictionary<Guid, string> roomNames)
    {
        var calibrations = new List<(string Name, string Period, List<(double Distance, double Rssi)> Points)>
        {
            ("built-in", "", RfidDistanceCalculator.CalibrationPoints.Select(p => (p.Distance, p.Rssi)).ToList())
        };

        calibrations.AddRange(roomCalibrations
            .Where(c => c.Points.Count > 0)
            .Select(c => (
                Name: CalibrationName(c, roomNames),
                Period: $",appliedAt,{c.AppliedAt:s},deactivatedAt,{(c.DeactivatedAt is null ? "active" : c.DeactivatedAt.Value.ToString("s"))}",
                Points: c.Points.Select(p => (p.Distance, p.Rssi)).ToList())));

        var header = new StringBuilder();
        var rows = new StringBuilder();
        rows.AppendLine("calibration,measuredDistanceM,measuredRssi,predictedDistanceM,absErrorM,relError");

        foreach (var (name, period, points) in calibrations)
        {
            var fit = RfidDistanceCalculator.Fit(points);

            double worstRel = 0;
            foreach (var (distance, rssi) in points.OrderBy(p => p.Distance))
            {
                var predicted = RfidDistanceCalculator.CalculateDistance(rssi, fit);
                var abs = Math.Abs(predicted - distance);
                var rel = distance == 0 ? 0 : abs / distance;
                worstRel = Math.Max(worstRel, rel);
                rows.AppendLine(string.Join(",", Csv(name), Num(distance), Num(rssi), Num(predicted), Num(abs), Num(rel)));
            }

            header.AppendLine($"# {name},referenceRssi,{Num(fit.ReferenceRssi)},pathLossExponent,{Num(fit.PathLoss)},"
                            + $"worstRelError,{Num(worstRel)},verdict,{Verdict(worstRel)}{period}");
        }

        File.WriteAllText(path, header.ToString() + rows);
    }

    /// <summary>The room's calibration in force at <paramref name="when"/>, or null if it was on the built-in one.</summary>
    private static RoomCalibration? InForceAt(IEnumerable<RoomCalibration> calibrations, Guid roomId, DateTime when) =>
        calibrations
            .Where(c => c.RoomId == roomId && c.Points.Count > 0)
            .Where(c => c.AppliedAt <= when && (c.DeactivatedAt is null || c.DeactivatedAt > when))
            .OrderByDescending(c => c.AppliedAt)
            .FirstOrDefault();

    private static string CalibrationName(RoomCalibration calibration, IReadOnlyDictionary<Guid, string> roomNames) =>
        $"room:{roomNames.GetValueOrDefault(calibration.RoomId, calibration.RoomId.ToString())}#{calibration.Id}";

    private static string Verdict(double worstRel) => worstRel switch
    {
        < 0.10 => "good (<10% worst error)",
        < 0.25 => "usable but loose (10-25%) - consider widening the match tolerance",
        _ => "poor (>25%) - the points do not follow one path-loss curve, re-take them"
    };

    private static string BuildSummary(List<ScanResult> scans, Options opts, bool hasTruth)
    {
        var analyzable = scans.Where(s => s.CandidateCount > 0).ToList();
        int n = analyzable.Count;

        int rssiCorrect = analyzable.Count(s => EpcEq(s.RssiOnlyEpc, s.GroundTruthEpc));
        int fusedCorrect = analyzable.Count(s => EpcEq(s.FusedEpc, s.GroundTruthEpc));
        int sinceCorrect = analyzable.Count(s => EpcEq(s.SinceFusedEpc, s.GroundTruthEpc));
        int fusedMatched = analyzable.Count(s => s.FusedEpc != null);
        int sinceMatched = analyzable.Count(s => s.SinceFusedEpc != null);
        int rescued = analyzable.Count(s => !EpcEq(s.RssiOnlyEpc, s.GroundTruthEpc) && EpcEq(s.FusedEpc, s.GroundTruthEpc));
        int broke = analyzable.Count(s => EpcEq(s.RssiOnlyEpc, s.GroundTruthEpc) && !EpcEq(s.FusedEpc, s.GroundTruthEpc));

        var conf = analyzable.Where(s => !double.IsNaN(s.FusedConfidence)).Select(s => s.FusedConfidence).OrderBy(x => x).ToList();

        string Pct(int k) => n == 0 ? "-" : $"{100.0 * k / n:0.0}% ({k}/{n})";

        var sb = new StringBuilder();
        sb.AppendLine("# Field-test analysis");
        sb.AppendLine();
        sb.AppendLine($"- Scans in `RackPositionsTags`: **{scans.Count}**  (analyzable, >=1 candidate: **{n}**)");
        sb.AppendLine($"- Window {opts.WindowSeconds}s / tolerance {opts.Tolerance} m / min reads {opts.MinReads}");
        sb.AppendLine($"- Ground truth: **{(hasTruth ? "from --truth file" : "the operator's stored EPC (see warning above)")}**");
        sb.AppendLine();
        sb.AppendLine("| Method | Correct | Matched |");
        sb.AppendLine("|---|---|---|");
        sb.AppendLine($"| RSSI ranking only | {Pct(rssiCorrect)} | - |");
        sb.AppendLine($"| RSSI + laser (fixed {opts.WindowSeconds}s window) | {Pct(fusedCorrect)} | {Pct(fusedMatched)} |");
        sb.AppendLine($"| RSSI + laser (since-window) **= what the app runs** | {Pct(sinceCorrect)} | {Pct(sinceMatched)} |");
        sb.AppendLine();
        sb.AppendLine($"- Laser **fixed** an RSSI-only mistake in **{rescued}** scan(s); **broke** a correct one in **{broke}**.");
        if (conf.Count > 0)
            sb.AppendLine($"- Fused confidence: median **{Median(conf):0.00}**, min {conf.First():0.00}, max {conf.Last():0.00}.");
        var noCandidates = scans.Count - n;
        if (noCandidates > 0)
            sb.AppendLine($"- **{noCandidates}** scan(s) had no candidate in the window (reader gap, or min-reads too high) - excluded above.");
        var zeroDistance = scans.Count(s => s.LaserDistanceM <= 0);
        if (zeroDistance > 0)
            sb.AppendLine($"- **{zeroDistance}** scan(s) stored a laser distance of 0 - the fuse cannot work there.");
        sb.AppendLine();
        sb.AppendLine("The handheld posts `since` (the control-tag read that opened the scan), which overrides");
        sb.AppendLine("`windowSeconds` in GetReadingWindow - so the since-window row is the live behaviour and the");
        sb.AppendLine("fixed-window rows are the counterfactual.");
        sb.AppendLine();
        sb.AppendLine("See `scans.csv` (per scan), `candidates.csv` / `candidates-since.csv` (per candidate), `param-sweep.csv` (tolerance x min-reads), `calibration.csv`.");
        return sb.ToString();
    }

    // ── ground truth ───────────────────────────────────────────────────────────

    internal static Dictionary<string, string> ReadTruth(string file)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in File.ReadAllLines(file))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#")) continue;
            var parts = line.Split(',');
            if (parts.Length < 2) continue;
            var key = parts[0].Trim();
            if (key.Equals("controlTagEpc", StringComparison.OrdinalIgnoreCase)) continue; // header
            var value = parts[1].Trim();
            if (key.Length > 0 && value.Length > 0) map[key] = value;
        }
        return map;
    }

    private static void WriteTruthTemplate(string path, List<SlotInfo> slots, Dictionary<int, string> rackNames)
    {
        var sb = new StringBuilder();
        sb.AppendLine("controlTagEpc,expectedTagEpc,rack,line,column");
        foreach (var s in slots.OrderBy(s => s.RackId).ThenBy(s => s.Line).ThenBy(s => s.Column))
            sb.AppendLine(string.Join(",", Csv(s.ControlTagEpc), "", Csv(rackNames.GetValueOrDefault(s.RackId, "?")), s.Line, s.Column));
        File.WriteAllText(path, sb.ToString());
    }

    // ── formatting helpers ─────────────────────────────────────────────────────

    private static bool EpcEq(string? a, string? b) =>
        a != null && b != null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static string Csv(string? value)
    {
        value ??= "";
        return value.Contains(',') || value.Contains('"')
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
    }

    private static string Num(double value) =>
        double.IsNaN(value) ? "" : value.ToString("0.####", CultureInfo.InvariantCulture);

    private static string Bool(bool value) => value ? "1" : "0";

    private static double Median(IReadOnlyList<double> sorted) =>
        sorted.Count == 0 ? double.NaN
        : sorted.Count % 2 == 1 ? sorted[sorted.Count / 2]
        : (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2;

    private sealed record SlotInfo(int RackPositionId, string ControlTagEpc, int RackId, int Line, int Column);

    private sealed record ScanResult(
        int Id, DateTime When, string Rack, int Line, int Column,
        string ControlTagEpc, string GroundTruthEpc, string TruthSource, string StoredEpc,
        float LaserDistanceM, int FixedWindowReads, int SinceWindowReads, int CandidateCount,
        string? RssiOnlyEpc, string? FusedEpc, double FusedConfidence, double FusedDistanceErrorM,
        string? SinceFusedEpc, double SinceConfidence, double SinceDistanceErrorM,
        List<TagReadingDto> Candidates, List<TagReadingDto> SinceCandidates, string Calibration);
}
