# Web app — reading a tag at a rack position

The browser app is what drives a read. The Arduino only fires the laser
(`3DTrackingProducts.Arduino`), the reader service only streams inventory into
`Log`, and every decision — which control tag, which product, what to store —
is made by JavaScript calling the API directly. This document walks the whole
process end to end.

There are **two flows**:

- **Register** — store a product at the slot marked by a control tag
  (`src/views/ScanProduct.vue`). This is the one that reads a control tag.
- **Query** — ask where a product ended up (`src/views/TagPositions.vue`). No
  control tag, no laser; a database lookup.

And one setup task, done on the floor like a scan: **calibrating** a room
(`src/views/Calibration.vue`, see Flow C).

All routes below are relative to `<API base>/api`. The base URL is configurable
at runtime from the Scan Product page (gear icon) and stored per device, because
the handheld runs on the factory floor where `localhost` is never right
(`src/services/api.js`).

---

## Who does what

| Component | Role |
|---|---|
| Reader service (separate machine) | Streams reads to `POST /logs` / `POST /logs/batch`. One `Log` = `{ TagEPC or ControlTagEPC, RSSI, Angle, IPAddress, Timestamp }` |
| Arduino (ESP8266 + JRT B605B laser) | Drives the laser only. Serves `GET /measure` → distance in metres for the browser to pull; never calls the API itself |
| Browser (`ScanProduct.vue`) | Orchestrates the register flow, calls the API directly |
| API | Analyses the log window, matches, persists |

---

## Prerequisites (one-time setup)

1. `Room` created — name, width, length.
2. `Rack` created in the room — name, `lines`, `columns`, `positionX`,
   `positionY` (where the rack stands on the room floor).
3. Control tags registered (`POST /controlTag`) — EPC + room.
4. Each slot (`RackPosition`) created binding `(line, column)` + control tag EPC
   + distance, via `POST /rackPositions`. A unique index on `RackPositions.EPC`
   enforces **one control tag ⇄ one slot**.
5. Reader service running and posting logs; its IP registered (an unregistered
   reader IP is rejected with `404` — that is a misconfiguration and should be
   loud).

`src/views/RoomLayout.vue` plots every rack in a room at its `(positionX,
positionY)` over a `width × length` grid (`GET /rooms/all` + `GET /racks`);
clicking a rack opens its matrix (`RackLayout.vue`). It is the quickest way to
see whether step 2 above is done and the positions look right.

---

## Flow A — register a product at slot X

The three-step stepper in `src/views/ScanProduct.vue`: **Position → Product →
Confirm**.

### Step 0 — reader health

The page polls
`GET /readings/tags/strongest?windowSeconds=5&includeControlTags=true&minimumReadCount=1`
every 5 s. Empty result → *"No recent reads — is the reader running?"*. Without
reads landing, nothing below can work, so it is stated up front.

### Step 1 — Position: read the control tag

1. The operator **stands on the slot** and aims the antenna (with the laser) at
   the control tag on the floor.
2. Browser → `GET /readings/controlTags/strongest?windowSeconds=5`.
   - The API calls `GetReadingWindow(windowSeconds: 5, maxAgeSeconds: 60)`. It
     pulls the last 60 s of logs, **anchors the window to the newest log**
     (not to the wall clock — the reader posts from another machine and may
     buffer or lag), then keeps the last 5 s.
   - `TagReadingAnalyzer.Aggregate` groups the window by EPC → one entry per EPC
     with median RSSI, read count, estimated distance, last-seen time.
   - Filter to `IsControlTag`, apply `RankByStrength` (≥ 3 reads, order by
     median RSSI desc, ties broken by recency), take the first.
   - `404` if no control tag was heard in the window.
3. Browser → `GET /rackPositions/controlTags/{epc}` → the slot: rack, room,
   `line`, `column`, EPC.
4. The UI shows *"Rack 1 · Line 2 · Column 1"* — the operator confirms they are
   where they think they are **before anything is recorded**. Advance to step 2.

### Step 2 — Product: identify the tag

1. The operator aims the antenna + laser at the box and measures. The laser
   returns a distance in metres. **Measure** button → `GET <laser>/measure` on
   the Arduino and drops the reading into the field; if no laser device URL is
   set (gear icon) the distance is typed by hand instead.
2. Browser → `POST /readings/match` with
   `{ laserDistance, windowSeconds: 5, since, roomId }`, where `roomId` is the
   room of the slot found in step 1 (its calibration converts RSSI to distance)
   and `since` is the `lastSeen`
   of the control tag read in step 1. The window then starts when the operator
   stopped aiming at the floor, so reads taken while the antenna pointed down do
   not skew the median RSSI. It is still bounded by `maxAgeSeconds`, and for the
   second product onward `since` is dropped (the antenna only points at boxes
   from then on).
   - Same window + `Aggregate`, now over the **non-control-tag** readings. The
     control tag is excluded: the operator is standing on it, so it reads very
     strongly even while they aim at the box, and it would win every time.
   - `TagReadingAnalyzer.MatchByLaserDistance`:
     1. Keep candidates with `readCount ≥ 3` and a valid estimated distance.
     2. Order by `|estimatedDistance − laserDistance|` asc, ties broken by
        median RSSI → the **candidate list**.
     3. `withinTolerance` = candidates within **0.75 m** of the laser reading.
     4. No candidate within tolerance → no match, but the candidate list is
        still returned.
     5. Winner = closest within tolerance.
        **Confidence** = `1 − (winnerError / runnerUpError)`, clamped to
        `[0, 1]`; `1.0` when there is only one candidate.
   - Returns `{ laserDistance, match, candidates[], distanceError, confidence }`.
3. The UI lists **every** candidate (EPC, estimated distance, median RSSI, read
   count) and marks the best with its confidence %.
4. `confidence < 0.3` → warning *"Close call between candidates — aim again, or
   pick one below"*. The operator can override the selection.

### Step 3 — Confirm: store

1. Summary table: rack, slot, control tag EPC, product EPC, distance.
2. Browser → `POST /rackPositions/tags` with
   `{ controlTagEpc, tagEpc, distance }`.
   - Validates both EPCs are present and `distance ≥ 0`.
   - Resolves the control tag → `RackPosition`. `404` if it is not assigned to a
     slot.
   - Checks the product EPC exists in `Tags`. `404` if not.
   - Creates `RackPositionTag { RackPositionId, TagEpc, Distance, Created = now }`.
     Registrations are **appended, never replaced** — a product that moves
     leaves a history and the most recent row is its current location.
   - Returns the registration with its `id`.
3. The UI keeps the position and returns to step 2 (several boxes usually go
   into the same slot). The snackbar offers **Undo** →
   `DELETE /rackPositions/tags/{id}`.

---

## Flow B — query where a product is

`src/views/TagPositions.vue`. No control tag, no laser — a database read.

1. The user picks a tag in the combobox and submits.
2. Browser → `GET /rackPositions/tags/{epc}/position`.
   - `GetLatestByTagEpcAsync` → the most recent `RackPositionTag` for that EPC.
   - Returns `line`, `column`, `distance`, `created`, rack (`id`, `name`,
     `lines`, `columns`, `positionX/Y`), room (`name`, `width`, `length`).
3. The view draws the rack matrix, lights the `(line, column)` cell, and plots
   the rack's `(x, y)` on the room floor (Highcharts).

Final answer to the user: *"Rack 1, line 2, column 1 — walk to x = 2.5 m,
y = 1.2 m in the Office room"*.

---

## Flow C — calibrate a room

**Warehouse → Calibration** (`src/views/Calibration.vue`). How RSSI falls off
with distance depends on the room, so each room can have its own calibration;
rooms without one use the built-in table in `RfidDistanceCalculator`.

1. Pick the room. The card at the top shows what it uses today
   (`GET /rfid/calibration?roomId=`): its own calibration or the built-in one,
   with RSSI₀, `n` and the worst error.
2. **Capture points.** Hold a tag steady at a known distance for 10 s, type the
   distance or press **Measure**, then **Capture** →
   `POST /rfid/calibration/capture` → median RSSI, reads, spread and a warning
   for a thin or noisy point. The first capture locks later ones to the same
   EPC, so a louder neighbour cannot slip in. Capturing at a distance already in
   the list replaces it; each point can be retaken or removed. Points in
   progress are kept per room in `localStorage`.
3. **Fit** → `POST /rfid/calibration/fit` → RSSI₀, `n`, predicted distance and
   error per point, and the verdict, side by side with what is in force.
4. **Apply** → `PUT /rfid/calibration/rooms/{roomId}`, with optional notes (TX
   power, posture, range). Scans in that room use it from the next reading. A
   fit with `n` ≤ 0 is refused. **Back to built-in** →
   `DELETE /rfid/calibration/rooms/{roomId}`.
5. **History** → `GET /rfid/calibration/rooms/{roomId}/history`. Nothing is
   deleted: every calibration the room has had is listed with the period it was
   in force, and **Apply again** →
   `POST /rfid/calibration/rooms/{roomId}/history/{id}/reapply` brings one back.

The C# snippet for the built-in table stays available under the fit, for when
the default itself should change (that one still needs a rebuild).

---

## Why the match algorithm is built this way

A 70 cm directional antenna has a wide lobe. Aiming it at one box reads that box
**and its neighbours**, and a reflection off a metal rack can make a
neighbouring tag read *stronger* than the intended one. Ranking by RSSI alone is
not enough. The laser supplies what RF cannot — the true distance to the point
being aimed at — so the two are fused:

1. **Collect** the reads in a short window, group by EPC.
2. **Denoise** with the **median** RSSI per tag (not mean, not max — a handful
   of reflections must not drag the estimate). Drop tags with fewer than
   `DefaultMinimumReadCount` (3) reads as noise.
3. **Convert** each median RSSI to a distance via the log-distance path loss
   model (`RfidDistanceCalculator`; constants fitted by least squares to real
   measurements).
4. **Arbitrate** with the laser: the tag whose estimated distance best agrees
   with the measured distance wins. Candidates beyond
   `DefaultToleranceMeters` (0.75 m) are rejected outright rather than allowed
   to win by default.
5. **Report confidence** as the margin over the runner-up. A near tie is
   surfaced to the operator to aim again rather than silently recorded.

| Constant (`TagReadingAnalyzer.cs`) | Default | Raise it when | Lower it when |
|---|---|---|---|
| `DefaultToleranceMeters` | 0.75 m | Correct tags are rejected as out of range | Neighbouring tags keep winning |
| `DefaultMinimumReadCount` | 3 | Spurious one-off reads become candidates | Genuine tags are dropped for being quiet |

---

## Known gaps

- **The operator must stay on the control tag** while aiming at the box. The
  laser measures *antenna → box*, but what gets stored is meant to be
  *control tag → box*. Those are the same number only while the operator stands
  on the control tag; stepping back to get a better angle quietly breaks it.
- **The calibration table predates the current antenna.** The points in
  `RfidDistanceCalculator.CalibrationPoints` were measured earlier in the
  project; re-take them with the 70 cm antenna in place
  (`POST /rfid/calibration/capture` + `/fit`).

### Closed

- ~~The 5 s window can be contaminated by reads taken while the antenna still
  pointed at the floor.~~ The product step now passes `since` = the control
  tag's `lastSeen`, so the window starts when step 1 ended
  (`GetReadingWindow`, `TagMatchResource.Since`).
- ~~The laser distance is typed by hand in `ScanProduct.vue`.~~ A **Measure**
  button calls the Arduino's `GET /measure` when a laser device URL is set in
  the settings dialog; manual entry stays as the fallback. The Arduino sketch
  sends CORS headers (`server.enableCORS(true)`) so the cross-origin call works.

---

## Endpoints used by these flows

| Route | Flow | Purpose |
|---|---|---|
| `GET /readings/tags/strongest` | A · step 0 | Reader heartbeat / preview of what is heard |
| `GET /readings/controlTags/strongest` | A · step 1 | Strongest control tag in the window |
| `GET /rackPositions/controlTags/{epc}` | A · step 1 | Which slot a control tag marks |
| `POST /readings/match` | A · step 2 | Fuse RSSI candidates with the laser distance |
| `POST /rackPositions/tags` | A · step 3 | Record a product at the slot |
| `DELETE /rackPositions/tags/{id}` | A · step 3 | Undo a mis-scan |
| `GET /rackPositions/tags/{epc}/position` | B | Where is this product? |
| `GET /rfid/calibration?roomId=` | C · step 1 | Calibration a room uses today |
| `POST /rfid/calibration/capture` | C · step 2 | Median RSSI at a known distance |
| `POST /rfid/calibration/fit` | C · step 3 | Fit and grade the points |
| `PUT /rfid/calibration/rooms/{roomId}` | C · step 4 | Apply to the room |
| `DELETE /rfid/calibration/rooms/{roomId}` | C · step 4 | Back to the built-in calibration |
| `GET /rfid/calibration/rooms/{roomId}/history` | C · step 5 | Every calibration the room has had |
| `POST /rfid/calibration/rooms/{roomId}/history/{id}/reapply` | C · step 5 | Apply an earlier one again |
| `POST /logs`, `POST /logs/batch` | (reader service) | Ingest raw reads |
