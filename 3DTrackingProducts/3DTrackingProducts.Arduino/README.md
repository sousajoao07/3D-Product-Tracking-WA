# Arduino — laser rangefinder on ESP8266

The handheld end of the system: an ESP8266 wired to a **JRT B605B** laser
rangefinder, serving a web page over WiFi that fires the laser, reads the
distance back over serial, and posts it to the API.

## Hardware

| | |
|---|---|
| Board | ESP8266 |
| Laser | JRT B605B — 2.0V–3.3V, 300mA+ |
| Serial | 19200 baud, 8N1, no handshake, on `Serial1` |

The module answers a measurement as `<MM>:<T><O>.<te><h><th>m,<SQ0..SQ3>`,
where the trailing `SQ` is a signal quality figure — **lower is more
reliable**. Measurement mode is selectable: `D` auto/normal, `M` slow/high
accuracy, `F` fast/low accuracy. The sketch currently uses `F`.

## Configuration

WiFi credentials and the API address live in `config.h`, which is **gitignored**
because it holds a password — anything committed to git stays in its history
even after being deleted.

```bash
cp LaserAntennaReader/config.h.example LaserAntennaReader/config.h
# then fill in your network and API address
```

`API_HOST` must be an address the ESP8266 itself can reach. A LAN address is
normal; a tunnel hostname works while developing.

## Status: this is the old flow

The sketch still implements **trilateration** — two control tags, then left,
right and height measurements, posted to `/api/tag2D/position` and
`/api/tag3D/position`. That approach was abandoned for being too imprecise with
a single directional antenna; see the [repository README](../README.md).

To match the current digital-twin flow it needs to become:

1. Aim at the **control tag** on the floor → `GET /api/readings/controlTags/strongest`
2. Aim at the **box**, measure with the laser → `POST /api/readings/match` with
   that distance, which identifies the product among the tags heard
3. Record → `POST /api/rackPositions/tags` with the control tag EPC, the
   product EPC and the distance

That is a smaller sketch than this one: three buttons rather than six, one
distance rather than five, and no timestamps to correlate — the API resolves
what the antenna is pointed at from the reader's own log stream.

Two known problems in the current code worth fixing while rewriting:

- **`postDataToWebApi` posts an empty body.** It builds `jsonPayload` and
  serializes it without ever populating it, so every field it carefully parses
  out of the incoming request is dropped. The API receives `{}`.
- **`readDistance` reads from `Serial`, not `Serial1`.** The laser is wired to
  `Serial1`, and the write calls target it correctly, but the reads and the
  `available()` loop use `Serial` — the USB link to the computer.

Note also that [`ScanProduct.vue`](../3DTrackingProducts.WebApp/tp-app/src/views/ScanProduct.vue)
in the web app already implements the three-step flow above in the browser. If
the operator's device can reach the API directly, that page may make a rewrite
of this sketch unnecessary — the ESP8266 would only need to expose the laser
reading.
