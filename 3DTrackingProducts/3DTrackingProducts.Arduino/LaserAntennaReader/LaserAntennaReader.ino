/**
 * ESP8266 + JRT B605B laser rangefinder — handheld scanner.
 *
 * Serves the three-step flow the operator uses to store a product:
 *   1. aim at the control tag on the floor  -> which rack slot is this
 *   2. aim at the box and fire the laser    -> which product is this
 *   3. confirm                              -> record it
 *
 * The page calls the API straight from the browser; this device only drives
 * the laser. The API sets CORS to allow any origin, so a page served from
 * here can reach it, and keeping the flow in JavaScript leaves the sketch
 * with one job instead of proxying and re-parsing every request.
 *
 * WIRING NOTE — the ESP8266's UART1 is transmit-only (GPIO2), so commands go
 * out on Serial1 while the laser's replies come back on Serial's RX (GPIO3).
 * That split is deliberate, not a mistake. Debug output shares Serial's TX.
 *
 * LASER MODULE: B605B from JRT — 2.0V~3.3V, 300mA+, 19200 8N1.
 */

// ── Laser commands ──────────────────────────────────────────────────────────
#define LASER_ON 'O'
#define LASER_OFF 'C'
#define AUTO_MODE 'D'   // normal accuracy
#define FAST_MODE 'F'   // low accuracy, quickest
#define SLOW_MODE 'M'   // high accuracy, slowest

// A measurement that has not answered within this long has failed. Generous
// on purpose: the module can take seconds to come up, and the original sketch
// waited forever rather than give up on a laser that would have answered.
#define MEASURE_TIMEOUT_MS 8000

// How long the module needs to settle after a command.
#define CMD_SETTLE_MS 500

// How long to wait for the module to acknowledge ON before sending ON again.
#define WAKE_RETRY_MS 600

#include <ESP8266WiFi.h>
#include <ESP8266WebServer.h>

// WiFi credentials and the API address. Copy config.h.example to config.h;
// config.h is gitignored so the password never reaches the repository.
#include "config.h"

ESP8266WebServer server(80);

/**
 * Whether the laser stays lit between measurements.
 *
 * The dot is the only aiming aid there is — with a wide-lobed antenna it is
 * what tells the operator they are actually on the tag rather than near it —
 * so leaving it on is the useful default. Turning it off saves the module and
 * avoids a laser burning while the device sits on a bench.
 */
bool keepLaserOn = true;

const char index_html[] PROGMEM = R"rawliteral(
<!DOCTYPE HTML><html>
<head>
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <meta charset="utf-8">
  <title>Scan Product</title>
  <link rel="icon" href="data:,">
  <style>
    :root {
      --ink:#195B6A; --accent:#5CE1E6; --on-accent:#12454f; --line:#d8dee0;
      --bg:#fff; --fg:#222; --panel:#f4f7f8; --panel-2:#eceff0;
      --muted:#5a6a6f; --rule:#eef2f3; --btn-fg:#fff; --btn-off:#9fb0b5;
      --go:#2e7d32; --sel:#f0fbfc; --laser-bg:rgba(255,255,255,.45); --dot:#9aa;
      --err-bg:#fdecec; --err-fg:#a33; --warn-bg:#fff5e0; --warn-fg:#8a5a00;
      --ok-bg:#e8f5e9; --ok-fg:#2e7d32;
    }
    /* Dark palette: follows the device setting, and the header button
       forces one via data-theme (which the :not() lets win). */
    @media (prefers-color-scheme: dark) {
      :root:not([data-theme="light"]) {
        --ink:#5CE1E6; --accent:#0d2c33; --on-accent:#d7f7f9; --line:#33414a;
        --bg:#12181b; --fg:#e7edef; --panel:#1b2429; --panel-2:#26323a;
        --muted:#9db0b6; --rule:#26323a; --btn-fg:#0b1417; --btn-off:#3c4a52;
        --go:#3fa246; --sel:#10313a; --laser-bg:rgba(255,255,255,.12); --dot:#6b7a80;
        --err-bg:#3a1f1f; --err-fg:#f2a6a6; --warn-bg:#3a2f14; --warn-fg:#f0cf8a;
        --ok-bg:#16301a; --ok-fg:#9fe0a6;
      }
    }
    :root[data-theme="dark"] {
      --ink:#5CE1E6; --accent:#0d2c33; --on-accent:#d7f7f9; --line:#33414a;
      --bg:#12181b; --fg:#e7edef; --panel:#1b2429; --panel-2:#26323a;
      --muted:#9db0b6; --rule:#26323a; --btn-fg:#0b1417; --btn-off:#3c4a52;
      --go:#3fa246; --sel:#10313a; --laser-bg:rgba(255,255,255,.12); --dot:#6b7a80;
      --err-bg:#3a1f1f; --err-fg:#f2a6a6; --warn-bg:#3a2f14; --warn-fg:#f0cf8a;
      --ok-bg:#16301a; --ok-fg:#9fe0a6;
    }
    * { box-sizing: border-box; }
    body { margin:0; font-family:-apple-system,BlinkMacSystemFont,sans-serif;
           background:var(--bg); color:var(--fg); }
    header { background:var(--accent); color:var(--on-accent); padding:14px 16px;
             display:flex; justify-content:space-between; align-items:center; gap:16px; }
    header b { font-size:1.05rem; }
    header span { font-size:.75rem; opacity:.8; }
    main { padding:12px; max-width:640px; margin:0 auto; }
    .step { border:1px solid var(--line); border-radius:10px; margin-bottom:12px; overflow:hidden; }
    .step > h2 { margin:0; padding:12px 14px; font-size:.95rem; background:var(--panel);
                 border-bottom:1px solid var(--line); display:flex; gap:8px; align-items:center; }
    .num { background:var(--ink); color:var(--btn-fg); width:22px; height:22px; border-radius:50%;
           display:inline-flex; align-items:center; justify-content:center; font-size:.8rem; flex:none; }
    .step.done > h2 .num { background:var(--go); color:#fff; }
    .body { padding:14px; }
    .hint { margin:0 0 12px; font-size:.85rem; color:var(--muted); }
    button { width:100%; padding:16px; font-size:1rem; border:0; border-radius:8px;
             background:var(--ink); color:var(--btn-fg); cursor:pointer; }
    button:disabled { background:var(--btn-off); cursor:not-allowed; }
    button.ghost { background:var(--panel-2); color:var(--ink); padding:11px; font-size:.9rem; }
    button.go { background:var(--go); color:#fff; }
    .row { display:flex; gap:8px; align-items:flex-end; }
    .row > * { flex:1; }
    .row > button { flex:0 0 42%; }
    label { display:block; font-size:.75rem; color:var(--muted); margin-bottom:4px; }
    input { width:100%; padding:14px; font-size:1.05rem; border:1px solid var(--line);
            border-radius:8px; background:var(--bg); color:var(--fg); }
    .card { border:1px solid var(--line); border-radius:8px; padding:12px; margin-top:12px; }
    .card .big { font-size:1.2rem; font-weight:600; }
    .card .sub { color:var(--muted); font-size:.85rem; margin-top:2px; }
    .epc { font-family:ui-monospace,monospace; font-size:.72rem; color:var(--muted); word-break:break-all; }
    .msg { padding:10px 12px; border-radius:8px; font-size:.85rem; margin-top:12px; }
    .err { background:var(--err-bg); color:var(--err-fg); }
    .warn { background:var(--warn-bg); color:var(--warn-fg); }
    .ok { background:var(--ok-bg); color:var(--ok-fg); }
    ul { list-style:none; padding:0; margin:12px 0 0; }
    li { border:1px solid var(--line); border-radius:8px; padding:10px 12px; margin-bottom:6px; cursor:pointer; }
    li.sel { border-color:var(--ink); background:var(--sel); }
    li .tag { float:right; font-size:.7rem; background:var(--ink); color:var(--btn-fg); padding:1px 7px; border-radius:9px; }
    table { width:100%; border-collapse:collapse; font-size:.9rem; }
    td { padding:6px 0; border-bottom:1px solid var(--rule); }
    td:first-child { color:var(--muted); width:38%; }
    .hidden { display:none; }
    .tools { display:flex; gap:7px; align-items:center; flex:none; }
    /* width:auto undoes the full-width button rule, which would otherwise
       stretch these across the header and shove them against the title. */
    .chip { width:auto; flex:none; white-space:nowrap; border:0; border-radius:16px;
            padding:6px 11px; font-size:.78rem; cursor:pointer;
            background:var(--laser-bg); color:var(--on-accent); }
    .laser { display:flex; align-items:center; gap:7px; }
    .dot { width:10px; height:10px; border-radius:50%; background:var(--dot); flex:none; }
    .laser.on .dot { background:#e53935; box-shadow:0 0 6px #e53935; }
  </style>
  <script>
    // Apply a saved theme override before first paint so there is no flash.
    try {
      var savedTheme = localStorage.getItem('theme');
      if (savedTheme) document.documentElement.setAttribute('data-theme', savedTheme);
    } catch (e) {}
  </script>
</head>
<body>
<header>
  <div>
    <b>Scan Product</b>
    <div><span id="api" style="font-size:.7rem; opacity:.75"></span></div>
  </div>
  <div class="tools">
    <button class="chip" id="themeBtn" onclick="toggleTheme()">
      <span id="themeTxt">Dark</span>
    </button>
    <button class="chip laser on" id="laserBtn" onclick="toggleLaser()">
      <i class="dot"></i><span id="laserTxt">Aim on</span>
    </button>
  </div>
</header>
<main>

  <section class="step" id="s1">
    <h2><i class="num">1</i> Position</h2>
    <div class="body">
      <p class="hint">Stand at the slot and aim the antenna at the control tag on the floor.</p>
      <button id="btnCtl" onclick="readControlTag()">Read control tag</button>
      <div id="ctlMsg"></div>
      <div id="ctlCard" class="card hidden">
        <div class="big" id="ctlRack"></div>
        <div class="sub" id="ctlSlot"></div>
        <div class="epc" id="ctlEpc"></div>
      </div>
    </div>
  </section>

  <section class="step" id="s2">
    <h2><i class="num">2</i> Product</h2>
    <div class="body">
      <p class="hint">Keep standing at the control tag, aim at the box, then measure.</p>
      <div class="row">
        <div>
          <label>Laser distance (m)</label>
          <input id="dist" type="number" step="0.001" min="0" placeholder="0.000">
        </div>
        <button class="ghost" id="btnLaser" onclick="measure()">Measure</button>
      </div>
      <button id="btnId" class="go" style="margin-top:10px" onclick="identify()">Identify product</button>
      <div id="idMsg"></div>
      <ul id="cands"></ul>
    </div>
  </section>

  <section class="step" id="s3">
    <h2><i class="num">3</i> Confirm</h2>
    <div class="body">
      <table id="summary"></table>
      <button id="btnSave" class="go" style="margin-top:12px" onclick="store()">Store product</button>
      <button class="ghost" style="margin-top:8px" onclick="resetAll()">Start over</button>
      <div id="saveMsg"></div>
      <button id="btnUndo" class="ghost hidden" style="margin-top:8px" onclick="undo()">Undo last</button>
    </div>
  </section>

</main>
<script>
var API = "";
var position = null;      // the rack slot resolved from the control tag
var ctlLastSeen = null;   // when the control tag was last heard; the product window starts there
var candidates = [];      // every tag heard, best match first
var picked = -1;          // which candidate the operator settled on
var lastId = null;        // registration id, so a mis-scan can be undone

// Below this the winner barely beat the runner-up: ask rather than tell.
var LOW_CONFIDENCE = 0.3;

function el(id) { return document.getElementById(id); }

function msg(where, text, kind) {
  el(where).innerHTML = text ? '<div class="msg ' + kind + '">' + text + '</div>' : '';
}

function busy(id, on, label) {
  el(id).disabled = on;
  el(id).textContent = on ? 'Working...' : label;
}

// The API may answer with a plain-text reason; fall back to a generic line.
function reason(response, body, fallback) {
  return (typeof body === 'string' && body) ? body : fallback;
}

async function call(path, options) {
  var res = await fetch(API + path, options);
  var text = await res.text();
  var data = null;
  try { data = JSON.parse(text); } catch (e) { data = text; }
  if (!res.ok) throw { body: data, status: res.status };
  return data;
}

async function readControlTag() {
  busy('btnCtl', true);
  msg('ctlMsg', '', '');
  el('ctlCard').classList.add('hidden');
  position = null;
  ctlLastSeen = null;

  try {
    var reading = await call('/api/readings/controlTags/strongest?windowSeconds=5');
    position = await call('/api/rackPositions/controlTags/' + encodeURIComponent(reading.epc));
    ctlLastSeen = reading.lastSeen;

    el('ctlRack').textContent = position.rack.name;
    el('ctlSlot').textContent = 'Line ' + position.line + ' · Column ' + position.column
                              + ' · ' + position.rack.room;
    el('ctlEpc').textContent = position.epc;
    el('ctlCard').classList.remove('hidden');
    el('s1').classList.add('done');
  } catch (e) {
    msg('ctlMsg', reason(e, e.body, 'No control tag detected. Aim at the floor tag and try again.'), 'err');
  } finally {
    busy('btnCtl', false, 'Read control tag');
  }
}

// Fires the laser through this device and drops the reading into the field,
// so the distance is measured rather than typed.
async function measure() {
  busy('btnLaser', true);
  try {
    var res = await fetch('/measure');
    var text = (await res.text()).trim();
    if (!res.ok) throw text;
    el('dist').value = text;
  } catch (e) {
    msg('idMsg', typeof e === 'string' && e ? e : 'The laser did not answer.', 'err');
  } finally {
    busy('btnLaser', false, 'Measure');
  }
}

async function identify() {
  var distance = parseFloat(el('dist').value);
  if (!(distance > 0)) { msg('idMsg', 'Measure the distance first.', 'err'); return; }
  if (!position) { msg('idMsg', 'Read the control tag first.', 'err'); return; }

  busy('btnId', true);
  msg('idMsg', '', '');
  el('cands').innerHTML = '';
  candidates = [];
  picked = -1;

  try {
    var result = await call('/api/readings/match', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ laserDistance: distance, windowSeconds: 5, since: ctlLastSeen || undefined })
    });

    candidates = result.candidates || [];
    if (!candidates.length) {
      msg('idMsg', 'No tags heard. Aim at the box and try again.', 'err');
      return;
    }

    picked = 0;
    render(result);

    if (!result.match) {
      msg('idMsg', 'Nothing sits at that distance. Check the reading, or pick a candidate.', 'warn');
    } else if (result.confidence < LOW_CONFIDENCE) {
      msg('idMsg', 'Close call between candidates — aim again, or pick one below.', 'warn');
    }
    el('s2').classList.add('done');
  } catch (e) {
    msg('idMsg', reason(e, e.body, 'Could not identify the product.'), 'err');
  } finally {
    busy('btnId', false, 'Identify product');
  }
}

function render(result) {
  var html = '';
  for (var i = 0; i < candidates.length; i++) {
    var c = candidates[i];
    var best = (i === 0 && result.match)
             ? '<span class="tag">' + Math.round(result.confidence * 100) + '%</span>' : '';
    html += '<li class="' + (i === picked ? 'sel' : '') + '" onclick="pick(' + i + ')">'
          + best
          + '<div class="epc">' + c.epc + '</div>'
          + '<div class="sub">' + c.estimatedDistance.toFixed(2) + ' m · RSSI '
          + c.medianRssi + ' · ' + c.readCount + ' reads</div></li>';
  }
  el('cands').innerHTML = html;
  summarise();
}

function pick(i) { picked = i; render({ match: null, confidence: 0 }); }

function summarise() {
  if (picked < 0 || !position) { el('summary').innerHTML = ''; return; }
  el('summary').innerHTML =
      '<tr><td>Rack</td><td>' + position.rack.name + '</td></tr>'
    + '<tr><td>Slot</td><td>Line ' + position.line + ' · Column ' + position.column + '</td></tr>'
    + '<tr><td>Product</td><td class="epc">' + candidates[picked].epc + '</td></tr>'
    + '<tr><td>Distance</td><td>' + parseFloat(el('dist').value).toFixed(2) + ' m</td></tr>';
}

async function store() {
  if (picked < 0 || !position) { msg('saveMsg', 'Nothing to store yet.', 'err'); return; }

  busy('btnSave', true);
  msg('saveMsg', '', '');

  try {
    var created = await call('/api/rackPositions/tags', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        controlTagEpc: position.epc,
        tagEpc: candidates[picked].epc,
        distance: parseFloat(el('dist').value)
      })
    });

    lastId = created.id;
    el('btnUndo').classList.remove('hidden');
    msg('saveMsg', 'Stored at ' + position.rack.name + ' L' + position.line + ' C' + position.column, 'ok');
    nextProduct();
  } catch (e) {
    msg('saveMsg', reason(e, e.body, 'Could not store the product.'), 'err');
  } finally {
    busy('btnSave', false, 'Store product');
  }
}

async function undo() {
  if (lastId === null) return;
  var id = lastId;
  lastId = null;
  el('btnUndo').classList.add('hidden');

  try {
    await call('/api/rackPositions/tags/' + id, { method: 'DELETE' });
    msg('saveMsg', 'Registration undone.', 'ok');
  } catch (e) {
    msg('saveMsg', reason(e, e.body, 'Could not undo.'), 'err');
  }
}

// Several boxes usually go into the same slot, so the position is kept and
// only the product is cleared. The step 1 timestamp goes too: from here the
// antenna only points at boxes, so there is no floor read to exclude.
function nextProduct() {
  el('dist').value = '';
  el('cands').innerHTML = '';
  el('summary').innerHTML = '';
  candidates = [];
  picked = -1;
  ctlLastSeen = null;
  el('s2').classList.remove('done');
  msg('idMsg', '', '');
}

function resetAll() {
  position = null;
  el('ctlCard').classList.add('hidden');
  el('s1').classList.remove('done');
  msg('ctlMsg', '', '');
  msg('saveMsg', '', '');
  nextProduct();
}

// The laser dot is the only aiming aid, so it stays lit by default; the
// operator can turn it off to spare the module when the device is idle.
var laserOn = true;

function paintLaser() {
  el('laserBtn').className = 'chip laser' + (laserOn ? ' on' : '');
  el('laserTxt').textContent = laserOn ? 'Aim on' : 'Aim off';
}

async function toggleLaser() {
  var wanted = !laserOn;
  try {
    var res = await fetch('/laser?on=' + (wanted ? '1' : '0'));
    var state = await res.json();
    laserOn = state.keepOn;
  } catch (e) {
    laserOn = wanted;  // the device may still have applied it
  }
  paintLaser();
}

// Dark mode follows the device setting until the operator picks one here;
// that choice is then remembered on the device.
function themeNow() {
  return document.documentElement.getAttribute('data-theme')
    || (window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light');
}

function paintTheme() {
  el('themeTxt').textContent = themeNow() === 'dark' ? 'Light' : 'Dark';
}

function toggleTheme() {
  var next = themeNow() === 'dark' ? 'light' : 'dark';
  document.documentElement.setAttribute('data-theme', next);
  try { localStorage.setItem('theme', next); } catch (e) {}
  paintTheme();
}

paintTheme();

// The API address is configured on the device, not baked into this page.
fetch('/config')
  .then(function (r) { return r.json(); })
  .then(function (c) {
    API = c.apiBaseUrl;
    el('api').textContent = API.replace(/^https?:\/\//, '');
  });

// Ask the device which state it is actually in, rather than assuming.
fetch('/laser')
  .then(function (r) { return r.json(); })
  .then(function (s) { laserOn = s.keepOn; paintLaser(); });
</script>
</body>
</html>
)rawliteral";

// ── Laser ───────────────────────────────────────────────────────────────────

/**
 * The last exchange with the module.
 *
 * Kept in globals, and the wake reported apart from the reply, because "no
 * distance" has three quite different causes and only the split tells them
 * apart. Globals rather than a returned struct: the Arduino builder generates
 * prototypes above the sketch, where a custom type is not yet declared.
 */
bool lastWoke = false;
unsigned long lastWakeMs = 0;
String lastWakeBytes = "";
String lastReply = "";

/** Reads bytes until the reply looks complete, or the deadline passes. */
String collectReply(unsigned long deadline) {
  String raw = "";

  while (millis() < deadline) {
    while (Serial.available()) {
      char c = Serial.read();

      if (c == '\r' || c == '\n') {
        if (raw.length() > 0) return raw;
        continue;
      }

      raw += c;

      // The reply ends at the signal quality digits that follow the comma.
      int comma = raw.indexOf(',');
      if (comma >= 0 && raw.length() - comma > 4) return raw;

      if (raw.length() > 120) return raw;  // runaway guard
    }
    yield();
  }

  return raw;
}

/**
 * Wakes the module and asks it to measure, leaving both halves in the globals
 * above.
 *
 * The wake is a handshake, not a delay. The B605B takes an unpredictable
 * moment to come up, and a measure command sent while it is still booting is
 * swallowed with no error at all — so ON is resent until the module speaks.
 * That is what the original sketch's loop was really doing; replacing it with
 * a fixed 500 ms wait is what stopped the readings working.
 *
 * If it never speaks the measurement is attempted anyway: some firmware stays
 * silent until asked, and one wasted command costs less than a false verdict.
 */
void runMeasurement(unsigned long timeoutMs, char mode) {
  lastWoke = false;
  lastWakeMs = 0;
  lastWakeBytes = "";
  lastReply = "";

  // Drop anything left over from a previous reading.
  while (Serial.available()) {
    Serial.read();
  }

  unsigned long start = millis();
  unsigned long deadline = start + timeoutMs;

  while (millis() < deadline && !lastWoke) {
    Serial1.write(LASER_ON);

    unsigned long retryAt = millis() + WAKE_RETRY_MS;
    while (millis() < retryAt && millis() < deadline) {
      if (Serial.available()) {
        lastWoke = true;
        break;
      }
      delay(10);
    }
  }
  lastWakeMs = millis() - start;

  // Let the acknowledgement finish arriving, then take it out of the buffer:
  // it is a greeting, not a distance, and leaving it there corrupts the parse.
  if (lastWoke) {
    delay(CMD_SETTLE_MS);
    while (Serial.available() && lastWakeBytes.length() < 80) {
      lastWakeBytes += (char)Serial.read();
    }
  }

  Serial1.write(mode);
  lastReply = collectReply(millis() + timeoutMs);
}

/**
 * Puts the beam back into the state the operator chose, after a measurement.
 *
 * The state is re-asserted rather than merely left alone: the module drops the
 * beam once it has measured, so doing nothing here would silently turn the
 * aiming dot off after the first reading and the operator would be aiming
 * blind for the next one.
 */
void restoreLaserState() {
  Serial1.write(keepLaserOn ? LASER_ON : LASER_OFF);
}

/**
 * Fires one measurement and returns the distance in meters, or an empty string
 * if nothing usable came back.
 */
String readDistance() {
  runMeasurement(MEASURE_TIMEOUT_MS, FAST_MODE);

  String distance = parseDistance(lastReply);
  if (distance.length() == 0) {
    // Some firmware answers the wake with the reading itself.
    distance = parseDistance(lastWakeBytes);
  }

  restoreLaserState();
  return distance;
}

/**
 * Pulls the numeric distance out of a module reply.
 *
 * The documented format is  <MM>:<T><O>.<te><h><th>m,<SQ0><SQ1><SQ2><SQ3>
 * for example  "F: 1.234m,0079". Distances under 10 m leave a space in the
 * tens digit, so the number sits between the colon and the 'm'. The *last*
 * colon is used, so a greeting still sitting in front of the reply cannot
 * shift the match.
 *
 * Modules and firmware revisions vary, so if that shape does not match, the
 * first number anywhere in the reply is used rather than reporting a failure
 * for what may be a perfectly good reading in a slightly different wrapper.
 */
String parseDistance(const String& raw) {
  int start = raw.lastIndexOf(':');
  int end = (start >= 0) ? raw.indexOf('m', start) : -1;

  if (start >= 0 && end > start) {
    String value = raw.substring(start + 1, end);
    value.trim();
    if (value.length() > 0 && isDigit(value[0])) return value;
  }

  // Fallback: first digit run, decimal point included.
  int i = 0;
  while (i < (int)raw.length() && !isDigit(raw[i])) i++;

  int from = i;
  bool seenDot = false;
  while (i < (int)raw.length() && (isDigit(raw[i]) || (raw[i] == '.' && !seenDot))) {
    if (raw[i] == '.') seenDot = true;
    i++;
  }

  return (i > from) ? raw.substring(from, i) : String("");
}

/**
 * The module reports faults as Er01..Er17 where the distance would be.
 *
 * Decoding them turns "the laser did not answer" into something the operator
 * can act on: "target out of range" is a question of aim, "power input too
 * low" is the supply. Without this the fallback parser would also read the
 * digits of "Er05" as a five centimetre distance.
 */
const char* laserError(const String& raw) {
  int at = raw.indexOf("Er");
  if (at < 0 || at + 4 > (int)raw.length()) return NULL;

  switch (raw.substring(at + 2, at + 4).toInt()) {
    case 1:  return "power input too low, the module needs 2.0V and 300mA+";
    case 2:  return "internal error";
    case 3:  return "module too cold (below -20C)";
    case 4:  return "module too hot (above +40C)";
    case 5:  return "target out of range";
    case 6:  return "measurement invalid";
    case 7:  return "background light too strong";
    case 8:  return "laser signal too weak, try a more reflective surface";
    case 9:  return "laser signal too strong";
    case 15: return "laser signal not stable";
    default: return "hardware fault";
  }
}

/** Renders bytes so non-printable characters are visible in the diagnostic. */
String describeBytes(const String& raw) {
  String out = "";
  for (unsigned int i = 0; i < raw.length(); i++) {
    char c = raw[i];
    if (c >= 32 && c < 127) {
      out += c;
    } else {
      out += "\\x";
      const char* hex = "0123456789ABCDEF";
      out += hex[(c >> 4) & 0x0F];
      out += hex[c & 0x0F];
    }
  }
  return out;
}

// ── Routes ──────────────────────────────────────────────────────────────────

void handleRoot() {
  server.send_P(200, "text/html", index_html);
}

void handleConfig() {
  server.send(200, "application/json", String("{\"apiBaseUrl\":\"") + API_BASE_URL + "\"}");
}

void handleMeasure() {
  String distance = readDistance();
  const char* fault = laserError(lastReply.length() > 0 ? lastReply : lastWakeBytes);

  if (fault != NULL) {
    server.send(504, "text/plain", String("The laser reported: ") + fault);
    return;
  }

  if (distance.length() == 0) {
    server.send(504, "text/plain",
                lastWoke
                    ? "The laser is awake but did not measure. Check the aim, then /raw"
                    : "The laser never answered. Check power and wiring, then /raw");
    return;
  }

  server.send(200, "text/plain", distance);
}

/**
 * Diagnostic: the whole exchange, so a failure can be placed without guessing.
 *
 *   woke false, bytes empty  -> nothing arrives at all: power, wiring, or the
 *                               module's TX is not on GPIO3.
 *   woke true, bytes empty   -> it is alive but ignored the measure command.
 *   bytes full of \xNN       -> bytes arrive but the baud rate is wrong.
 *   bytes sensible, no
 *   distance and no error    -> the reply shape differs from the expected one
 *                               and parseDistance needs adjusting to match.
 *
 * Accepts ?ms= to lengthen the timeout and ?mode=D|M|F to try a slower, more
 * accurate measurement mode than the F the page uses.
 */
void handleRaw() {
  unsigned long timeout = MEASURE_TIMEOUT_MS;
  if (server.hasArg("ms")) {
    timeout = (unsigned long)server.arg("ms").toInt();
    if (timeout < 200 || timeout > 20000) timeout = MEASURE_TIMEOUT_MS;
  }

  char mode = FAST_MODE;
  if (server.hasArg("mode")) {
    char wanted = server.arg("mode").charAt(0);
    if (wanted == AUTO_MODE || wanted == SLOW_MODE || wanted == FAST_MODE) mode = wanted;
  }

  runMeasurement(timeout, mode);
  restoreLaserState();

  const char* fault = laserError(lastReply.length() > 0 ? lastReply : lastWakeBytes);

  String body = String("{\"woke\":") + (lastWoke ? "true" : "false") + ","
              + "\"wakeMs\":" + lastWakeMs + ","
              + "\"wakeBytes\":\"" + describeBytes(lastWakeBytes) + "\","
              + "\"bytes\":\"" + describeBytes(lastReply) + "\","
              + "\"length\":" + lastReply.length() + ","
              + "\"distance\":\"" + parseDistance(lastReply) + "\","
              + "\"error\":" + (fault != NULL ? String("\"") + fault + "\"" : String("null")) + ","
              + "\"mode\":\"" + mode + "\","
              + "\"timeoutMs\":" + timeout + "}";

  server.send(200, "application/json", body);
}

/**
 * Probe: sends one ASCII character to the module and reports what came back.
 *
 * The B605B's command set is not published. The vendor's own sketch uses O, C,
 * D, M and F; users of the module report S as well; and the official manual for
 * the sibling series documents eighteen commands with nothing for a buzzer. So
 * a candidate cannot be looked up — it has to be tried on the hardware and
 * *heard*, which is what this is for. Load /send?c=S, listen, move on.
 *
 * Printable characters only, and that limit is the safety. The module's
 * persistent settings — its address and its measurement offset — live behind
 * multi-byte frames beginning 0xAA, which a lone printable letter cannot form.
 * A probe therefore cannot leave a silent distance offset behind and poison a
 * calibration run, which is the one failure here that would be expensive.
 */
void handleSend() {
  String arg = server.arg("c");
  if (arg.length() != 1) {
    server.send(400, "text/plain", "Pass exactly one character, e.g. /send?c=S");
    return;
  }

  char command = arg.charAt(0);
  if (command < 32 || command > 126) {
    server.send(400, "text/plain", "Printable ASCII only — see the note on handleSend");
    return;
  }

  unsigned long timeout = 1500;
  if (server.hasArg("ms")) {
    timeout = (unsigned long)server.arg("ms").toInt();
    if (timeout < 200 || timeout > 20000) timeout = 1500;
  }

  while (Serial.available()) {
    Serial.read();
  }

  Serial1.write(command);
  String reply = collectReply(millis() + timeout);

  String body = String("{\"sent\":\"") + command + "\","
              + "\"bytes\":\"" + describeBytes(reply) + "\","
              + "\"length\":" + reply.length() + ","
              + "\"timeoutMs\":" + timeout + "}";

  server.send(200, "application/json", body);
}

/**
 * Sets whether the laser stays lit for aiming. The choice sticks, so it also
 * decides what happens after each measurement.
 */
void handleLaser() {
  if (server.hasArg("on")) {
    String value = server.arg("on");
    keepLaserOn = (value == "1" || value == "true");
  }

  Serial1.write(keepLaserOn ? LASER_ON : LASER_OFF);

  server.send(200, "application/json", String("{\"keepOn\":") + (keepLaserOn ? "true" : "false") + "}");
}

void setup() {
  // UART0: debug out on TX, laser replies in on RX.
  Serial.begin(19200);
  delay(10);

  // UART1: transmit only, carries commands to the laser.
  Serial1.begin(19200, SERIAL_8N1);
  delay(10);

  WiFi.mode(WIFI_STA);

#ifdef STATIC_IP
  // A fixed address, so the operator's bookmark survives between sessions.
  // Parsed from strings rather than taken as four IPAddress literals: it keeps
  // config.h readable, and a typo degrades to DHCP instead of failing to build.
  IPAddress address, gateway, subnet, dns;
  if (address.fromString(STATIC_IP) && gateway.fromString(GATEWAY)
      && subnet.fromString(SUBNET) && dns.fromString(DNS_SERVER)) {
    WiFi.config(address, gateway, subnet, dns);
  } else {
    Serial.println("config.h has a malformed static address — using DHCP");
  }
#endif

  WiFi.begin(WIFI_SSID, WIFI_PASSWORD);
  while (WiFi.status() != WL_CONNECTED) {
    delay(1000);
    Serial.println("Connecting to WiFi..");
  }
  Serial.println(WiFi.localIP());

  Serial1.write(LASER_ON);
  delay(CMD_SETTLE_MS);

  // The web app (served from another origin) calls GET /measure to pull the laser
  // reading straight into its scan form, so the browser needs the CORS header.
  server.enableCORS(true);

  server.on("/", handleRoot);
  server.on("/config", handleConfig);
  server.on("/measure", handleMeasure);
  server.on("/raw", handleRaw);      // diagnostic, see handleRaw
  server.on("/send", handleSend);    // probe, see handleSend
  server.on("/laser", handleLaser);  // GET /laser?on=1|0 ; no argument reports state
  server.begin();
}

void loop() {
  server.handleClient();
}
