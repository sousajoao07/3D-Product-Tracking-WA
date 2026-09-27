# 3D Tracking Products

Locating products in a warehouse with passive UHF RFID tags and a single directional antenna.

Asking "where is this box?" and getting back "Rack 1, line 2, column 1 — walk to x=2.5 m, y=1.2 m
in the Office room".

---

## How this works, and why

The original approach was to compute each tag's position by trilateration from RSSI. It was
abandoned: with one directional antenna, in a room full of metal racks, RSSI-derived positions were
far too imprecise to be useful.

The system now uses a **digital twin** of the rack layout instead, which removes position
mathematics from the problem entirely:

- Every slot of every rack has a **control tag** physically fixed to the floor in front of it.
- The control tag is registered once, against a rack and a `(line, column)` in that rack's matrix.
- To store a product, the operator stands at the slot, aims at the control tag, then at the product.
- The system records "this product is at the slot marked by that control tag".

The hard problem becomes identification rather than estimation: not "where is this tag in 3D space"
(an ill-conditioned estimation problem) but "which of these known tags is the antenna pointed at" (a
classification problem over a finite set).

### The identification problem

A 70 cm directional antenna has a wide lobe. Aiming it at one box reads that box **and its
neighbours**, and a reflection off a metal rack can easily make a neighbouring tag read *stronger*
than the intended one. Ranking by RSSI alone is therefore not enough.

The laser mounted on the antenna supplies what RF cannot: the true distance to the point being aimed
at. So the two are fused:

1. **Collect** the reads in a short window and group them by EPC.
2. **Denoise** by taking the *median* RSSI per tag, not the mean or the max — a handful of
   reflections must not drag the estimate. Tags with fewer than a few reads are dropped as noise.
3. **Convert** each tag's median RSSI into an estimated distance via the path loss model.
4. **Arbitrate** with the laser: the tag whose estimated distance best agrees with the measured
   distance wins. Candidates further than a tolerance from the laser reading are rejected outright
   rather than being allowed to win by default.
5. **Report confidence** as the margin over the runner-up. A near tie is surfaced to the operator to
   aim again, rather than silently recorded as a coin flip.

Step 4 is the point of the whole design. Given identical RF candidates, a laser reading of 1.5 m and
one of 2.0 m produce *different, correct* answers.

---

## Domain model

```
Room  (name, width, length)
 └── Rack  (name, lines, columns, positionX, positionY)   ← where the rack stands on the room floor
      └── RackPosition  (line, column, EPC)               ← one slot; EPC is its control tag
           └── RackPositionTag  (tagEpc, distance, created)  ← a product stored at that slot
```

- `Rack.positionX/positionY` answer **"where do I walk?"**; `RackPosition.line/column` answer
  **"which shelf do I look at?"**. A product lookup returns both.
- A control tag maps to exactly one rack position (enforced by a unique index on `RackPositions.EPC`).
- `RackPositionTag` rows are **appended, never replaced**. A product that moves leaves a history; the
  most recent row is its current location.
- `Log` holds raw reads (EPC, RSSI, timestamp, reader IP) posted by the reader service.

---

## Running it

### Database

SQL Server on port 1433. The project has been run against `mcr.microsoft.com/azure-sql-edge`:

```bash
docker run -e 'ACCEPT_EULA=1' -e 'MSSQL_SA_PASSWORD=<password>' \
  -p 1433:1433 --name sqlserver -d mcr.microsoft.com/azure-sql-edge
```

The connection string lives in `3DTrackingProducts.Api/appsettings.json`.

### API

```bash
cd 3DTrackingProducts.Api
dotnet ef database update    # apply migrations
dotnet run                   # https://localhost:7168  (Swagger at /swagger)
```

### Web app

```bash
cd 3DTrackingProducts.WebApp/tp-app
npm install
npm run serve
```

The API address is configurable at runtime from the app (gear icon on the Scan Product page) and
remembered per device — the handheld runs on the factory floor, where `localhost` is never the right
address. The build-time default can be set with `VUE_APP_API_BASE_URL`.

### Tests

```bash
# note: the project file is 3DTrackingProductsTests.csproj, the folder is 3DTrackingProducts.Tests
dotnet test 3DTrackingProducts.Tests/3DTrackingProductsTests.csproj

# a single suite
dotnet test 3DTrackingProducts.Tests/3DTrackingProductsTests.csproj \
  --filter "FullyQualifiedName~TagReadingAnalyzerTests"

# frontend lint
cd 3DTrackingProducts.WebApp/tp-app && npx vue-cli-service lint --no-fix src/
```

---

## Calibrating the antenna

**This matters more than anything else for real-world accuracy.** The RSSI-to-distance conversion
uses the log-distance path loss model:

```
rssi = ReferenceRssi − 10 · n · log₁₀(d / ReferenceDistance)
```

Neither `ReferenceRssi` nor the path loss exponent `n` is a textbook constant — both depend on the
antenna and on how much metal surrounds it. `n` was previously hardcoded to the generic indoor value
of 3.0, which was wrong by 94% at 2 m against the project's own measurements. Both are now **fitted
by least squares** to a table of real measurements, so recalibrating means replacing that table — no
formula editing.

Calibration is **per room**. A room with its own measurements uses them; any other room falls back to
the built-in table (`CalibrationPoints` in
[`Utils/RFIDDistanceCalculator.cs`](3DTrackingProducts.Api/Utils/RFIDDistanceCalculator.cs)). A room's
calibration is stored in the database (`RoomCalibrations`) and takes effect on the next reading, with
no rebuild. Calibrations are never overwritten: applying a new one, or going back to built-in, only
closes the current one (`DeactivatedAt`), so each room keeps its full history with the period each
calibration was in force and any notes on how it was measured. The scan page passes the room of the slot being scanned to `POST /api/readings/match`, so
candidate distances there always use that room's calibration.

**The measurements have to be taken physically with the antenna in place.** The endpoints below turn
those measurements into the constants; they cannot substitute for taking them.

### From the web app

**Warehouse → Calibration** runs the whole workflow below on the handheld: pick the room, hold a tag
at a known distance (typed, or taken with the same **Measure** button as the scan page), **Capture**,
repeat across the range, **Fit**, compare with what the room uses today, and **Apply**. Points in
progress are kept on the device, so a reload does not lose them. **History** lists every calibration
the room has had and can apply an earlier one again; **Back to built-in** stops using the room's own
calibration without deleting it.

### The workflow, by hand

1. **Put a tag at a measured distance** from the antenna and aim at it. Use the laser for the
   distance — guessing here poisons everything downstream.

2. **Capture what the antenna hears**, holding the aim steady while the reader streams:

   ```bash
   curl -k -X POST https://localhost:7168/api/rfid/calibration/capture \
     -H 'Content-Type: application/json' \
     -d '{"distance": 1.0, "windowSeconds": 10}'
   ```

   It returns the median RSSI, the number of reads behind it, and the spread. It warns when a point
   is too thin (under 10 reads) or too unsteady (RSSI ranging over 15) to be worth keeping —
   re-take those rather than recording them.

3. **Repeat across your working range.** At least three distances, ideally five, spanning the
   shortest and longest distances you actually work at. Keep the antenna orientation and the
   surroundings identical between points; changing them mid-calibration is what produces a curve
   nothing fits.

4. **Fit the model** to the points you collected:

   ```bash
   curl -k -X POST https://localhost:7168/api/rfid/calibration/fit \
     -H 'Content-Type: application/json' \
     -d '{"points": [
           {"distance": 0.5, "rssi": 205.1},
           {"distance": 1.0, "rssi": 198.5},
           {"distance": 1.5, "rssi": 191.2},
           {"distance": 2.0, "rssi": 186.4},
           {"distance": 3.0, "rssi": 178.9}
         ]}'
   ```

   You get back the fitted constants, the distance the model predicts for each measured point, the
   worst error, a verdict, and a `calibrationPointsSnippet` ready to paste. This runs **the same fit
   the runtime uses**, so what it reports is how the system will actually behave.

5. **Read the verdict before adopting it.** Under 10% worst error is good; 10–25% is usable but
   loose (consider widening the match tolerance); above that the measurements do not follow a single
   path loss curve and should be re-taken.

6. **Apply it to the room** it was measured in:

   ```bash
   curl -k -X PUT https://localhost:7168/api/rfid/calibration/rooms/<roomId> \
     -H 'Content-Type: application/json' \
     -d '{"points": [ ...same points as the fit... ]}'
   ```

   Points where the signal does not weaken with distance (a fitted `n` ≤ 0) are refused: fitting
   them is how a bad session is diagnosed, but applying them would make every distance in the room
   NaN. To change the **built-in** table instead, paste the snippet over `CalibrationPoints` and
   rebuild.

7. **Confirm** with `GET /api/rfid/calibration?roomId=<roomId>`, which reports the calibration that
   room now uses and whether it is its own or the built-in one.

Two more values are tuned by experience rather than derived, in
[`Utils/TagReadingAnalyzer.cs`](3DTrackingProducts.Api/Utils/TagReadingAnalyzer.cs):

| Constant | Default | Raise it when | Lower it when |
|---|---|---|---|
| `DefaultToleranceMeters` | 0.75 m | Correct tags are being rejected as out of range | Neighbouring tags keep winning |
| `DefaultMinimumReadCount` | 3 | Spurious one-off reads become candidates | Genuine tags are dropped for being quiet |

---

## Analysing a field session

After a data-collection session, every reader read is in `Logs` and every completed scan is a row
in `RackPositionsTags` (with the laser distance and a timestamp). That is enough to redo the whole
identification analysis offline — no second trip to the floor. `3DTrackingProducts.Analysis` does it,
calling the same `TagReadingAnalyzer` and `RfidDistanceCalculator` the API runs, so the numbers
match the live system.

```bash
# 1. before the session, note which box goes in which slot
dotnet run --project 3DTrackingProducts.Analysis -- --make-truth-template
#    fill the expectedTagEpc column of field-analysis/truth-template.csv

# 2. after the session
dotnet run --project 3DTrackingProducts.Analysis -- --truth field-analysis/truth-template.csv
```

It writes, to `field-analysis/`:

| File | What |
|---|---|
| `summary.md` | RSSI-only vs. laser-fused accuracy, how often the laser fixed (or broke) an RSSI-only pick, confidence spread |
| `scans.csv` | one row per scan: ground truth, both picks, whether each was right, confidence, distance error, plus the same for the `since`-anchored window |
| `candidates.csv` | one row per candidate: median RSSI, read count, estimated vs. laser distance, rank |
| `param-sweep.csv` | fused accuracy and match rate across a grid of `--tolerance` × `--min-reads` |
| `calibration.csv` | the built-in calibration and every room calibration ever applied (with in-force period), predicted vs. measured distance per point, fit verdicts. Each scan is replayed with the calibration in force at its time, named in the `calibration` column of `scans.csv` |

Without `--truth` it falls back to the EPC the operator stored, which only shows operator overrides,
not whether the system was right — so record the ground truth.

---

## API reference

### Readings — what is the antenna pointed at

| Endpoint | Purpose |
|---|---|
| `GET /api/readings/controlTags/strongest` | The control tag most likely being aimed at |
| `GET /api/readings/tags/strongest` | Tags heard in the window, strongest first |
| `POST /api/readings/match` | Fuse RSSI candidates with a laser distance to identify one tag |
| `GET /api/rfid/distance/{rssi}` | Distance implied by an RSSI value |
| `GET /api/rfid/calibration?roomId=` | The calibration a room uses (built-in without `roomId`), with its fit quality |
| `POST /api/rfid/calibration/capture` | Median RSSI for a tag held at a known distance |
| `POST /api/rfid/calibration/fit` | Fit the model to measured points and grade the result |
| `PUT /api/rfid/calibration/rooms/{roomId}` | Make measured points (and optional `notes`) a room's calibration; the previous one goes to history |
| `GET /api/rfid/calibration/rooms/{roomId}/history` | Every calibration the room has had, newest first, with its in-force period |
| `POST /api/rfid/calibration/rooms/{roomId}/history/{id}/reapply` | Put an earlier calibration back in force (as a new entry) |
| `DELETE /api/rfid/calibration/rooms/{roomId}` | Put a room back on the built-in calibration; its own stays in history |

The reading endpoints (`/readings/*`) take an optional `roomId` and estimate distances with that
room's calibration.
Reading windows are **anchored to the most recent read**, not to the wall clock, because the reader
service posts from another machine and may buffer or lag. A `maxAgeSeconds` guard (default 60 s)
stops a stopped reader from serving stale readings as if they were current.

### Warehouse

| Endpoint | Purpose |
|---|---|
| `GET/POST/PATCH/DELETE /api/racks` | Racks, including their position on the room floor |
| `GET/POST/PUT/DELETE /api/rackPositions` | Slots in a rack, each bound to a control tag |
| `GET /api/rackPositions/controlTags/{epc}` | Which slot a control tag marks |
| `POST /api/rackPositions/tags` | Record a product at the slot marked by a control tag |
| `DELETE /api/rackPositions/tags/{id}` | Undo a mis-scan |
| `GET /api/rackPositions/tags/{epc}/position` | **Where is this product?** — room, rack x/y, line, column |

### Ingestion

| Endpoint | Purpose |
|---|---|
| `POST /api/logs` | One read |
| `POST /api/logs/batch` | Up to 1000 reads in one request — **65× faster**, prefer this |

Unregistered EPCs are accepted and dropped (`202`), not rejected: an antenna hears whatever passes
in front of it, so stray factory tags are normal traffic rather than errors. An unregistered reader
IP *is* rejected (`404`) — that is a configuration mistake and should be loud.

---

## The handheld flow

### On the floor

A rack with four slots has four control tags stuck to the floor in front of it, one per slot. Each
is registered once against that rack and a `(line, column)`, and never moves again. The tags on the
floor *are* the digital twin: they are what makes a slot addressable without any position maths.

To store a box, the operator stands at the slot and:

1. **Aims at the control tag** on the floor. The system reads it and answers which rack and slot
   that is — confirmation they are where they think they are, before anything is recorded.
2. **Aims the antenna and laser at the box.** The laser measures the distance; the antenna hears the
   box along with whatever else is nearby.
3. **Records** the control tag EPC, the identified box EPC, and the distance.

### Why the operator stands at the control tag

The laser measures **antenna to box**, but what gets stored is meant to be **control tag to box**.
Those are the same number only because the operator is standing at the control tag when they aim.
If they step back to get a better angle, the recorded distance quietly stops meaning what it says.

### In the app

`Scan Product` walks these three steps: **Position**, **Product**, **Confirm**. Every candidate the
antenna heard is listed alongside the match with a confidence score, so a doubtful call can be
overridden rather than silently accepted. An *Undo* action removes the last registration.

Control tags are excluded from the product match. The operator is standing on one, so it reads very
strongly even while they aim at the box, and without that exclusion it would win every time.

After storing, the app returns to the Product step rather than Position: several boxes usually go
into the same slot, and re-aiming at the floor tag each time would be wasted work.

---

## Known gaps

- **The calibration table predates the current antenna.** The three points in it were measured
  earlier in the project; the tooling to replace them is built and tested, but the measurements
  themselves have not been re-taken with the 70 cm antenna now in use. This is the first thing to do
  before trusting distances in the field.
- **A fast operator can contaminate the product reading.** Both scan steps look at a 5 second window
  of reads. If less than that passes between aiming at the floor tag and aiming at the box, the
  product step's window still contains reads taken while the antenna pointed at the floor — a
  different orientation and a different distance to the box. Those reads shift the median RSSI, and
  the median is exactly what gets compared against the laser to pick the tag.

  The fix is to start the product window when the operator starts aiming at the box, rather than
  counting back a fixed number of seconds. The cleanest version costs the operator nothing: step 1
  already knows the timestamp of its last read, so step 2 can use it as the window start.

  Two things decide whether this is worth building, both answerable only on the floor: how long
  actually passes between the two aims (if always more than 5 seconds, the problem is theoretical),
  and whether the operator really stays at the control tag while aiming — see *Why the operator
  stands at the control tag* above, since the recorded distance depends on it.

- **The laser distance is typed by hand** in the scan flow. It should come from the laser directly;
  that depends on how the hardware exposes it.
- **The reader service still posts one read at a time.** Point it at `/api/logs/batch`.
- **Room origin is a convention, not enforced.** `(0,0)` is assumed to be a room corner, with x
  along the width and y along the length. Be consistent when measuring.
- The older trilateration code (`Tag3DPosition`, `PairAntenna`, `CalculatePosition`) is still present
  and is not part of this flow.
