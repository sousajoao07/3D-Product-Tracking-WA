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
rangefinder driver:

Every response carries `Access-Control-Allow-Origin: *` (`server.enableCORS(true)`)
so the web app — served from another origin — can pull a reading from
`GET /measure` straight into its scan form instead of the operator typing it.

| Route | |
|---|---|
| `GET /measure` | Fire the laser, return the distance in meters. `504` if it does not answer |
| `GET /laser?on=1\|0` | Keep the aiming dot lit, or not. No argument reports the current state |
| `GET /raw` | Diagnostic — the whole exchange with the module. `?ms=` lengthens the timeout, `?mode=D\|M\|F` picks a measurement mode |
| `GET /send` | Probe — sends one ASCII character to the module and reports the reply. `?c=S`, optional `?ms=` |
| `GET /config` | The API address this device is configured with |

## The aiming dot

The laser is the only aiming aid there is. With a wide-lobed antenna, the dot
is what tells the operator they are on the tag rather than merely near it, so
**it stays lit by default** and the header carries a toggle to turn it off when
the device is idle.

The choice sticks, and is **re-asserted after every measurement**: the module
drops the beam once it has measured, so the sketch has to switch it back on
rather than simply leave it alone. Without that the dot goes dark after the
first reading and the operator aims the next one blind.

The module is always woken and lit *for* the reading regardless — that is
required to get an answer at all — so the toggle governs what happens between
readings, not during them.

## Dark mode

The page follows the phone's `prefers-color-scheme` on its own — every colour is
a CSS variable with a dark palette behind a media query, so a phone set to dark
serves a dark page with no code running. The header carries a **Dark / Light**
toggle for when the operator wants the other one anyway (a bright aisle, a dim
storeroom); that choice is written to `localStorage` and re-applied before the
first paint on the next visit, so it does not flash the wrong theme. It lives on
the device's browser, not the ESP8266 — each phone remembers its own.

## The beeper

The module beeps on each measurement and there is no known way to stop it from
the sketch. The vendor's own code uses `O`, `C`, `D`, `M` and `F`; users of the
B605B report `S` as well; and the official manual for the sibling series
documents eighteen binary commands — versions, serial number, input voltage,
address, offset, laser on/off, one-shot and continuous measurement in three
modes, stop, error — with nothing for a buzzer.

`/send?c=<char>` exists to settle that empirically: it transmits one character
and reports the reply, so a candidate can be tried and *heard*. If one silences
the beeper, it becomes a header toggle beside the aiming one.

The probe accepts printable characters only, and that limit is the point. The
module's persistent settings — address and measurement **offset** — live behind
multi-byte frames starting `0xAA`, which a lone printable letter cannot form. A
stray probe therefore cannot leave a permanent distance offset behind and
quietly corrupt a calibration run.

Failing that, the buzzer is a component on the module's own board: tape or hot
glue muffles it, desoldering removes it. JRT give `jane.l@jrt-measure.com` for
protocol questions.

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

### A fixed address for the device

By default the router hands out an address by DHCP, so the URL the operator
bookmarks changes between sessions. Defining `STATIC_IP`, `GATEWAY`, `SUBNET`
and `DNS_SERVER` together in `config.h` pins it instead. A malformed value
falls back to DHCP rather than failing to build, so a typo costs a session
rather than a debugging afternoon.

Pick an address **outside the router's DHCP pool**, or reserve it there — an
address inside the pool can be handed to something else while the device is off,
and then two machines claim it.

The alternative is a **DHCP reservation on the router**, keyed to the device's
MAC. It leaves no address in the sketch, which matters if the device ever joins
a different network: a hardcoded `192.168.68.x` is wrong everywhere else, while
a reservation simply does not apply and DHCP takes over. If the ESP8266 lives on
one network, pin it in `config.h`; if it moves, reserve it on the router.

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

## When the laser does not answer

The module is **woken with ON before every measurement**, and the wake is a
handshake rather than a delay: ON is resent until the module actually speaks.
It takes an unpredictable moment to come up, and a measure command sent while
it is still booting is swallowed without an error — the reading simply never
arrives. The original sketch's loop was doing exactly this. A first rewrite
replaced it with a fixed 500 ms wait, which is why readings stopped working.

Whatever the module says while waking is read and discarded before the measure
command goes out, so a greeting cannot be mistaken for a distance.

`/measure` now says which half failed — never answered, versus awake but did
not measure — and reports the module's own `Er01..Er17` codes in words
(*"target out of range"*, *"power input too low"*). Those matter twice over:
without decoding them, the fallback parser reads the digits of `Er05` as a five
centimetre distance. For anything else, `/raw` shows the entire exchange:

| `/raw` shows | Cause |
|---|---|
| `woke: false`, empty `bytes` | Nothing is arriving. Power, wiring, or the module's TX is not on GPIO3 |
| `woke: true`, empty `bytes` | Alive, but it ignored the measure command. Try `/raw?ms=15000`, and `?mode=M` |
| `bytes` full of `\xNN` | Bytes arrive but the baud rate is wrong |
| Sensible `bytes`, no `distance`, no `error` | The reply shape differs from the expected one; adjust `parseDistance` |

`wakeMs` is worth a glance: a wake that takes seconds points at a module
browning out and restarting rather than one that is merely slow.

Two hardware causes worth ruling out before suspecting the code:

- **Current.** The module needs 300 mA+. Powered from the ESP8266's own 3.3 V
  pin it may simply not have enough, especially with WiFi drawing peaks — a
  classic cause of a module that never replies.
- **GPIO3 contention.** If USB is connected for power, the USB-serial adapter
  also drives GPIO3, fighting the laser's TX on the same line. Try running from
  an external supply with USB unplugged.

## Differences from the original sketch

The serial exchange is the part that had to change, so it is worth knowing how
it now differs from the version that worked under the trilateration flow:

- `readDistance` **times out** instead of blocking forever, so a silent laser
  returns a `504` rather than hanging the web server. The budget is 8 s per
  phase, deliberately generous.
- It reads until the signal-quality digits after the comma, or a line ending,
  rather than assuming everything waiting in the buffer belongs to one reply.
- The input buffer is drained before each measurement, so a stale reply cannot
  be served as the current one.
- `parseDistance` uses the **last** colon in the reply and falls back to the
  first number in it, so neither a leftover greeting nor a slightly different
  wrapper loses a good reading.

The sketch compiles for `esp8266:esp8266:nodemcuv2`; the serial exchange still
deserves a careful first run.
