using System.Globalization;
using System.Text.Json;

namespace _3DTrackingProducts.Analysis;

/// <summary>Locates the API's DefaultConnection so the tool works with no --conn argument.</summary>
internal static class ConnectionStrings
{
    public static string? FindFromApiSettings()
    {
        var here = AppContext.BaseDirectory;
        var candidates = new[]
        {
            Path.Combine(here, "..", "..", "..", "..", "3DTrackingProducts.Api", "appsettings.json"),
            Path.Combine(Directory.GetCurrentDirectory(), "3DTrackingProducts.Api", "appsettings.json"),
            Path.Combine(Directory.GetCurrentDirectory(), "..", "3DTrackingProducts.Api", "appsettings.json"),
            Path.Combine(Directory.GetCurrentDirectory(), "appsettings.json"),
        };

        foreach (var candidate in candidates)
        {
            var full = Path.GetFullPath(candidate);
            if (!File.Exists(full)) continue;

            using var doc = JsonDocument.Parse(File.ReadAllText(full));
            if (doc.RootElement.TryGetProperty("ConnectionStrings", out var cs)
                && cs.TryGetProperty("DefaultConnection", out var dc))
                return dc.GetString();
        }

        return null;
    }
}

/// <summary>Command-line options for the field-test analysis. See the header of Program.cs.</summary>
public sealed class Options
{
    public string? ConnectionString { get; private set; }
    public string OutDir { get; private set; } = "field-analysis";
    public string? TruthFile { get; private set; }
    public bool MakeTruthTemplate { get; private set; }
    public int WindowSeconds { get; private set; } = 5;
    public double Tolerance { get; private set; } = 0.75;
    public int MinReads { get; private set; } = 3;
    public int MaxAgeSeconds { get; private set; } = 60;

    public const string Usage = """
        Usage: dotnet run --project 3DTrackingProducts.Analysis -- [options]

          --conn "<string>"        connection string (default: DefaultConnection from the API's appsettings.json)
          --out <dir>              output directory (default: field-analysis)
          --truth <file.csv>       ground truth per slot: columns controlTagEpc,expectedTagEpc
          --make-truth-template    write field-analysis/truth-template.csv from the current slots and exit
          --window <seconds>       reading window (default: 5)
          --tolerance <m>          laser match tolerance (default: 0.75)
          --min-reads <n>          minimum reads for a candidate (default: 3)
          --max-age <seconds>      reader-silence guard (default: 60)
        """;

    public static Options Parse(string[] args)
    {
        var o = new Options();

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--conn":
                    o.ConnectionString = Next(args, ref i);
                    break;
                case "--out":
                    o.OutDir = Next(args, ref i);
                    break;
                case "--truth":
                    o.TruthFile = Next(args, ref i);
                    break;
                case "--make-truth-template":
                    o.MakeTruthTemplate = true;
                    break;
                case "--window":
                    o.WindowSeconds = ParseInt(Next(args, ref i), "--window");
                    break;
                case "--tolerance":
                    o.Tolerance = ParseDouble(Next(args, ref i), "--tolerance");
                    break;
                case "--min-reads":
                    o.MinReads = ParseInt(Next(args, ref i), "--min-reads");
                    break;
                case "--max-age":
                    o.MaxAgeSeconds = ParseInt(Next(args, ref i), "--max-age");
                    break;
                case "-h" or "--help":
                    throw new ArgumentException(Usage);
                default:
                    throw new ArgumentException($"Unknown argument: {args[i]}");
            }
        }

        if (o.TruthFile != null && !File.Exists(o.TruthFile))
            throw new ArgumentException($"Truth file not found: {o.TruthFile}");
        if (o.WindowSeconds <= 0 || o.MinReads <= 0 || o.MaxAgeSeconds <= 0 || o.Tolerance <= 0)
            throw new ArgumentException("--window, --tolerance, --min-reads and --max-age must be positive.");

        return o;
    }

    private static string Next(string[] args, ref int i)
    {
        if (i + 1 >= args.Length)
            throw new ArgumentException($"Missing value after {args[i]}");
        return args[++i];
    }

    private static int ParseInt(string s, string name) =>
        int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v)
            ? v
            : throw new ArgumentException($"{name} expects an integer, got '{s}'");

    private static double ParseDouble(string s, string name) =>
        double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v)
            ? v
            : throw new ArgumentException($"{name} expects a number, got '{s}'");
}
