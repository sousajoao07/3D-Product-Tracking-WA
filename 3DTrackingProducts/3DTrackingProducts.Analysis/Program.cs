// Field-test analysis for the 3D-Product-Tracking POC.
//
// After a data-collection session, every reader read is in `Logs` and every completed scan is a
// row in `RackPositionsTags` (with the laser distance and a timestamp). That is enough to redo the
// whole identification analysis offline, with no second trip to the floor:
//
//   * accuracy of the RSSI-only ranking vs. the laser-fused match (the headline comparison),
//   * the effect of the "since" reading window (start at the control-tag read, not a fixed 5 s),
//   * a sweep of the tolerance / minimum-read-count parameters,
//   * the antenna calibrations in force (built-in and per room) and their fit quality.
//
// It calls the same TagReadingAnalyzer and RfidDistanceCalculator the API uses, so the figures
// match the running system.
//
//   dotnet run --project 3DTrackingProducts.Analysis -- [options]      (see Options.Usage)

using _3DTrackingProducts.Api.Data;
using _3DTrackingProducts.Analysis;
using Microsoft.EntityFrameworkCore;

Options opts;
try
{
    opts = Options.Parse(args);
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

var connectionString = opts.ConnectionString ?? ConnectionStrings.FindFromApiSettings();
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine(
        "No connection string. Pass --conn \"...\", or run so that 3DTrackingProducts.Api/appsettings.json is reachable.");
    return 1;
}

var dbOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
    .UseSqlServer(connectionString)
    .Options;

using var db = new ApplicationDbContext(dbOptions);

try
{
    return FieldAnalysis.Run(db, opts, Console.Out);
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Analysis failed: {ex.Message}");
    return 1;
}
