# Arduino — handheld scanner

An ESP8266 wired to a **JRT B605B** laser rangefinder. It serves the page the
operator uses to store a product, and fires the laser on request.

## What it does

The three steps of a registration, on one page:

1. **Position** — aim at the control tag on the floor. The page asks the API
   which tag is being heard most strongly and which rack slot it marks, so the
   operator sees *"Rack 1 · Line 2 · Column 1"* before anything is recorded.
2. **Product** — aim at the box and press **Measure**. The laser reading drops
   into the field on its own, and the API identifies the product among the tags
   it heard, showing every candidate with a confidence score.
3. **Confirm** — review and store. **Undo** removes the registration.

After storing it clears only the product and keeps the position: several boxes
usually go into the same slot.

## Why the page calls the API directly

The sketch drives the laser and nothing else. All API calls happen from the
browser, which works because the API allows any origin.

Proxying them through the ESP8266 would mean parsing and re-emitting every
request on a device with tens of kilobytes of RAM, and would duplicate logic
that already exists. Keeping the flow in JavaScript makes the sketch a
rangefinder driver: `/measure`, `/laserOn`, `/laserOff`, `/config`.

## Wiring

| | |
|---|---|
| Board | ESP8266 |
| Laser | JRT B605B — 2.0V–3.3V, 300mA+ |
| Serial | 19200 baud, 8N1, no handshake |

The ESP8266's **UART1 is transmit-only** (GPIO2), so it cannot receive. Commands
therefore go out on `Serial1` while the module's replies come back on `Serial`'s
RX (GPIO3), with debug output sharing `Serial`'s TX (GPIO1). This split looks
odd but is forced by the hardware.

A reply reads `<MM>:<T><O>.<te><h><th>m,<SQ0..SQ3>` — for example
`F: 1.234m,0079`. The trailing signal quality is **lower for more reliable**
results. Distances under 10 m leave a space in the tens digit, so the number is
taken from between the colon and the `m`. Measurement mode is selectable: `D`
auto/normal, `M` slow/high accuracy, `F` fast/low accuracy. The sketch uses `F`;
if readings prove noisy during calibration, `M` is the knob to turn.

## Configuration

WiFi credentials and the API address live in `config.h`, which is **gitignored**
because it holds a password — anything committed to git stays in its history
even after being deleted.

```bash
cp LaserAntennaReader/config.h.example LaserAntennaReader/config.h
```

`API_BASE_URL` has to resolve **from the operator's phone**, not from the
ESP8266, since the browser is what calls it.

## Putting the API on the local network

The default launch profile binds to `localhost`, so nothing else on the network
can reach it. There is a `LAN` profile for field testing that binds to every
interface over plain HTTP:

```bash
cd 3DTrackingProducts.Api
dotnet run --launch-profile LAN        # http://0.0.0.0:5115
```

Then point `API_BASE_URL` at this machine's address on the network:

```bash
ipconfig getifaddr en0                 # e.g. 192.168.68.106
```

Two things catch people out:

- **Plain HTTP, not HTTPS.** The development certificate is self-signed and a
  browser will refuse `fetch()` to it without a word in the page — the request
  simply fails. That is why the `LAN` profile serves HTTP only.
- **The address changes.** It comes from DHCP, so re-check it before a session
  rather than trusting what is in `config.h` from last time. A static lease on
  the router is worth setting up if this becomes routine.

On macOS also check the firewall is not blocking inbound connections:

```bash
/usr/libexec/ApplicationFirewall/socketfilterfw --getglobalstate
```

Phone and ESP8266 must both be on the same network as the API — the same one
named in `WIFI_SSID`.

## Known issue in the original sketch

The previous version's `postDataToWebApi` built a `DynamicJsonDocument`,
serialized it without ever populating it, and posted `{}`. Every field it
parsed out of the incoming request was discarded. That function is gone — the
browser now posts to the API itself — but it is worth knowing if old
measurements look empty in the database.

*(An earlier note here claimed `readDistance` reading from `Serial` was a bug.
It was not: UART1 cannot receive, so reading from `Serial` is the only option.)*

## Untested on hardware

This rewrite has not been run on the device — there was no ESP8266 or laser
available. The laser exchange in particular deserves a careful first run:

- `readDistance` now **times out** after 4 s instead of blocking forever, so a
  laser that never answers returns a `504` rather than hanging the web server.
- It reads until the signal-quality digits after the comma, or a line ending,
  rather than assuming everything waiting in the buffer belongs to one reply.
- The input buffer is drained before each measurement, so a stale reply cannot
  be returned as the current one.

If the parse misbehaves, print `raw` in `readDistance` and compare against the
format above.
