<template>
  <v-container class="pa-2" fluid>
    <!-- Reader status: a capture only measures what the reader is posting, so it is stated up front. -->
    <v-alert :type="readerAlert.type" dense text class="mb-3">
      {{ readerAlert.message }}
    </v-alert>

    <v-select
      v-model="roomId"
      :items="rooms"
      item-text="name"
      item-value="id"
      label="Room"
      outlined
      dense
      hide-details
      class="mb-3"
      :loading="loadingRooms"
      @change="onRoomChanged"
    ></v-select>

    <v-alert v-if="roomsError" type="error" dense text>{{ roomsError }}</v-alert>

    <template v-if="roomId">
      <!-- ── What the room uses today ─────────────────────────────────────── -->
      <v-card outlined class="mb-3">
        <v-card-text class="pb-2">
          <div class="d-flex align-center">
            <div class="text-subtitle-1 font-weight-medium">In force</div>
            <v-spacer></v-spacer>
            <v-chip v-if="inForce" x-small :color="inForce.isRoomCalibration ? 'primary' : ''">
              {{ inForce.isRoomCalibration ? "This room's own" : "Built-in" }}
            </v-chip>
          </div>

          <v-progress-linear v-if="loadingInForce" indeterminate class="mt-2"></v-progress-linear>

          <template v-if="inForce">
            <div class="text-caption grey--text mb-2">
              <template v-if="inForce.isRoomCalibration">Applied {{ formatDate(inForce.appliedAt) }}</template>
              <template v-else>No calibration of its own in force — using the table built into the API.</template>
            </div>
            <div v-if="inForce.notes" class="text-body-2 mb-2">{{ inForce.notes }}</div>
            <div class="d-flex flex-wrap" style="gap: 16px">
              <div><span class="grey--text">RSSI₀</span> {{ fmt(inForce.referenceRssi, 1) }}</div>
              <div><span class="grey--text">n</span> {{ fmt(inForce.pathLossExponent, 2) }}</div>
              <div><span class="grey--text">Worst error</span> {{ fmt(inForce.worstErrorPercent, 1) }}%</div>
            </div>
          </template>
        </v-card-text>
        <v-card-actions v-if="inForce && inForce.isRoomCalibration">
          <v-spacer></v-spacer>
          <v-btn text small color="error" @click="confirmReset = true">Back to built-in</v-btn>
        </v-card-actions>
      </v-card>

      <!-- ── Step 1: capture points ───────────────────────────────────────── -->
      <v-card outlined class="mb-3">
        <v-card-text>
          <div class="text-subtitle-1 font-weight-medium mb-1">1. Capture points</div>
          <p class="text-body-2 grey--text text--darken-1 mb-3">
            Hold a tag steady at a known distance for {{ captureWindowSeconds }} s, then capture.
            Repeat across the working range — at least two distances, ideally four or five.
          </p>

          <div class="d-flex align-start mb-3" style="gap: 8px">
            <v-text-field
              v-model="distance"
              type="number"
              step="0.01"
              min="0"
              label="Distance (m)"
              outlined
              hide-details="auto"
            ></v-text-field>
            <v-btn
              v-if="laserConfigured"
              large
              color="secondary"
              class="mt-1"
              :loading="measuring"
              @click="measure"
            >
              <v-icon left>mdi-crosshairs</v-icon>
              Measure
            </v-btn>
          </div>

          <v-alert v-if="measureError" type="error" dense text class="mb-3">{{ measureError }}</v-alert>

          <!-- The strongest tag is taken by default. Once a point is in, later captures stick to
               that tag, so a neighbour heard louder for a moment cannot slip into the table. -->
          <div v-if="lockedEpc" class="d-flex align-center mb-3">
            <span class="text-caption grey--text mr-2">Tag</span>
            <v-chip small close @click:close="lockedEpc = ''">{{ lockedEpc }}</v-chip>
          </div>

          <v-btn
            block
            x-large
            color="primary"
            :loading="capturing"
            :disabled="!distanceValid"
            @click="capture"
          >
            <v-icon left>mdi-record-circle-outline</v-icon>
            Capture
          </v-btn>

          <v-alert v-if="captureError" type="error" dense text class="mt-3 mb-0">{{ captureError }}</v-alert>
        </v-card-text>

        <v-list v-if="sortedPoints.length" dense class="pt-0">
          <v-subheader>{{ sortedPoints.length }} point{{ sortedPoints.length === 1 ? "" : "s" }}</v-subheader>
          <v-list-item v-for="point in sortedPoints" :key="point.distance">
            <v-list-item-content>
              <v-list-item-title>
                {{ fmt(point.distance, 2) }} m · RSSI {{ fmt(point.rssi, 1) }}
              </v-list-item-title>
              <v-list-item-subtitle>
                {{ point.readCount }} reads · spread {{ fmt(point.rssiSpread, 0) }}
              </v-list-item-subtitle>
              <v-list-item-subtitle v-if="point.warning" class="warning--text text-wrap">
                {{ point.warning }}
              </v-list-item-subtitle>
            </v-list-item-content>
            <v-list-item-action class="flex-row">
              <v-btn icon small title="Retake at this distance" @click="retake(point)">
                <v-icon small>mdi-refresh</v-icon>
              </v-btn>
              <v-btn icon small title="Remove" @click="removePoint(point)">
                <v-icon small>mdi-delete</v-icon>
              </v-btn>
            </v-list-item-action>
          </v-list-item>
        </v-list>
      </v-card>

      <!-- ── Step 2: fit and compare ─────────────────────────────────────── -->
      <v-card outlined class="mb-3">
        <v-card-text>
          <div class="text-subtitle-1 font-weight-medium mb-3">2. Fit</div>

          <v-btn block large color="primary" :loading="fitting" :disabled="!canFit" @click="fit">
            <v-icon left>mdi-chart-bell-curve-cumulative</v-icon>
            Fit
          </v-btn>
          <div v-if="!canFit" class="text-caption grey--text mt-1">
            Needs points at two or more different distances.
          </div>

          <v-alert v-if="fitError" type="error" dense text class="mt-3 mb-0">{{ fitError }}</v-alert>

          <template v-if="result">
            <v-alert :type="verdictType" dense text class="mt-3 mb-2">{{ result.verdict }}</v-alert>

            <v-simple-table dense class="mb-2">
              <thead>
                <tr><th></th><th class="text-right">New</th><th class="text-right">In force</th></tr>
              </thead>
              <tbody>
                <tr>
                  <td>RSSI₀</td>
                  <td class="text-right">{{ fmt(result.referenceRssi, 1) }}</td>
                  <td class="text-right grey--text">{{ inForce ? fmt(inForce.referenceRssi, 1) : "—" }}</td>
                </tr>
                <tr>
                  <td>n</td>
                  <td class="text-right">{{ fmt(result.pathLossExponent, 2) }}</td>
                  <td class="text-right grey--text">{{ inForce ? fmt(inForce.pathLossExponent, 2) : "—" }}</td>
                </tr>
                <tr>
                  <td>Worst error</td>
                  <td class="text-right">{{ fmt(result.worstErrorPercent, 1) }}%</td>
                  <td class="text-right grey--text">{{ inForce ? fmt(inForce.worstErrorPercent, 1) + "%" : "—" }}</td>
                </tr>
              </tbody>
            </v-simple-table>

            <v-simple-table dense>
              <thead>
                <tr>
                  <th class="text-right">Measured</th>
                  <th class="text-right">RSSI</th>
                  <th class="text-right">Predicted</th>
                  <th class="text-right">Error</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="point in result.points" :key="point.measuredDistance">
                  <td class="text-right">{{ fmt(point.measuredDistance, 2) }} m</td>
                  <td class="text-right">{{ fmt(point.measuredRssi, 1) }}</td>
                  <td class="text-right">{{ fmt(point.predictedDistance, 2) }} m</td>
                  <td class="text-right" :class="errorClass(point.errorPercent)">
                    {{ fmt(point.errorPercent, 1) }}%
                  </td>
                </tr>
              </tbody>
            </v-simple-table>
          </template>
        </v-card-text>
      </v-card>

      <!-- ── Step 3: apply ───────────────────────────────────────────────── -->
      <v-card v-if="result" outlined class="mb-3">
        <v-card-text>
          <div class="text-subtitle-1 font-weight-medium mb-1">3. Apply</div>
          <p class="text-body-2 grey--text text--darken-1 mb-3">
            Scans in {{ roomName }} will estimate distances with this fit from the next reading on.
            Other rooms are not affected.
          </p>

          <v-btn
            block
            x-large
            color="success"
            :loading="applying"
            :disabled="!canApply"
            @click="confirmApply = true"
          >
            <v-icon left>mdi-check-circle</v-icon>
            Apply to {{ roomName }}
          </v-btn>
          <div v-if="!canApply" class="text-caption error--text mt-1">
            The signal does not weaken with distance in these points, so they cannot be applied.
          </div>

          <v-alert v-if="applyError" type="error" dense text class="mt-3 mb-0">{{ applyError }}</v-alert>

          <!-- For changing the built-in table itself, which still needs a rebuild of the API. -->
          <v-expansion-panels flat class="mt-3">
            <v-expansion-panel>
              <v-expansion-panel-header class="px-0 text-body-2">
                Code for the built-in table
              </v-expansion-panel-header>
              <v-expansion-panel-content>
                <pre class="snippet">{{ result.calibrationPointsSnippet }}</pre>
                <v-btn small text class="mt-1" @click="copySnippet">
                  <v-icon small left>mdi-content-copy</v-icon>
                  Copy
                </v-btn>
              </v-expansion-panel-content>
            </v-expansion-panel>
          </v-expansion-panels>
        </v-card-text>
      </v-card>

      <!-- ── Everything this room has used ─────────────────────────────────── -->
      <v-card v-if="history.length" outlined class="mb-3">
        <v-card-text class="pb-0">
          <div class="text-subtitle-1 font-weight-medium">History</div>
          <div class="text-caption grey--text">
            Nothing is deleted: a calibration that is replaced or dropped stays here, with the
            period it was in force.
          </div>
        </v-card-text>
        <v-list dense>
          <v-list-item v-for="entry in history" :key="entry.calibrationId">
            <v-list-item-content>
              <v-list-item-title>
                #{{ entry.calibrationId }} · RSSI₀ {{ fmt(entry.referenceRssi, 1) }} ·
                n {{ fmt(entry.pathLossExponent, 2) }} · worst {{ fmt(entry.worstErrorPercent, 1) }}%
                <v-chip v-if="entry.isActive" x-small color="primary" class="ml-1">in force</v-chip>
              </v-list-item-title>
              <v-list-item-subtitle>
                {{ formatDate(entry.appliedAt) }} →
                {{ entry.isActive ? "now" : formatDate(entry.deactivatedAt) }} ·
                {{ entry.points.length }} points
              </v-list-item-subtitle>
              <v-list-item-subtitle v-if="entry.notes" class="text-wrap">{{ entry.notes }}</v-list-item-subtitle>
            </v-list-item-content>
            <v-list-item-action v-if="!entry.isActive">
              <v-btn small text color="primary" :loading="reapplyingId === entry.calibrationId" @click="reapply(entry)">
                Apply again
              </v-btn>
            </v-list-item-action>
          </v-list-item>
        </v-list>
      </v-card>
    </template>

    <v-dialog v-model="confirmApply" max-width="400">
      <v-card>
        <v-card-title class="text-h6">Apply calibration?</v-card-title>
        <v-card-text>
          {{ roomName }} will use RSSI₀ {{ result ? fmt(result.referenceRssi, 1) : "" }} and
          n {{ result ? fmt(result.pathLossExponent, 2) : "" }} from now on. What it uses today stays in
          the history.
          <v-text-field
            v-model="notes"
            label="Notes (optional)"
            placeholder="TX 17 dBm, handheld, 0.5–2.5 m"
            hint="What these were measured under, for when you read them back later."
            persistent-hint
            class="mt-4"
          ></v-text-field>
        </v-card-text>
        <v-card-actions>
          <v-spacer></v-spacer>
          <v-btn text @click="confirmApply = false">Cancel</v-btn>
          <v-btn color="success" text @click="apply">Apply</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <v-dialog v-model="confirmReset" max-width="400">
      <v-card>
        <v-card-title class="text-h6">Back to built-in?</v-card-title>
        <v-card-text>
          Scans in {{ roomName }} will use the table built into the API. Its own calibration stays
          in the history and can be applied again.
        </v-card-text>
        <v-card-actions>
          <v-spacer></v-spacer>
          <v-btn text @click="confirmReset = false">Cancel</v-btn>
          <v-btn color="error" text @click="reset">Use built-in</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <v-snackbar v-model="snackbar" :color="snackbarColor" top timeout="4000">{{ snackbarText }}</v-snackbar>
  </v-container>
</template>

<script>
import api, { getLaserBaseUrl } from "../services/api";

// How far back a capture looks. Long enough to collect well over the API's minimum of ten reads,
// short enough that the operator can hold the tag still for it.
const CAPTURE_WINDOW_SECONDS = 10;

const ROOM_STORAGE_KEY = "calibrationRoomId";
const DRAFT_STORAGE_PREFIX = "calibrationDraft:";

// Browser storage can be missing or refuse writes (private mode, full quota). The page must keep
// working without it; it only saves the operator from losing points to a reload on the floor.
function readStorage(key) {
  try {
    return localStorage.getItem(key);
  } catch (e) {
    return null;
  }
}

function writeStorage(key, value) {
  try {
    if (value === null) localStorage.removeItem(key);
    else localStorage.setItem(key, value);
  } catch (e) {
    // Nothing to do: the draft simply won't survive a reload.
  }
}

export default {
  name: "CalibrationView",

  data() {
    return {
      rooms: [],
      roomId: readStorage(ROOM_STORAGE_KEY) || null,
      loadingRooms: false,
      roomsError: "",

      inForce: null,
      loadingInForce: false,
      history: [],
      reapplyingId: null,
      notes: "",

      captureWindowSeconds: CAPTURE_WINDOW_SECONDS,
      distance: "",
      lockedEpc: "",
      points: [],
      capturing: false,
      captureError: "",

      laserUrl: getLaserBaseUrl(),
      measuring: false,
      measureError: "",

      result: null,
      fitting: false,
      fitError: "",

      applying: false,
      applyError: "",
      confirmApply: false,
      confirmReset: false,

      readerLastSeen: null,
      readerPollId: null,

      snackbar: false,
      snackbarText: "",
      snackbarColor: "success",
    };
  },

  computed: {
    roomName() {
      const room = this.rooms.find((r) => r.id === this.roomId);
      return room ? room.name : "this room";
    },

    laserConfigured() {
      return !!this.laserUrl;
    },

    distanceValid() {
      return Number(this.distance) > 0;
    },

    sortedPoints() {
      return [...this.points].sort((a, b) => a.distance - b.distance);
    },

    canFit() {
      return new Set(this.points.map((p) => p.distance)).size >= 2;
    },

    canApply() {
      return !!this.result && Number(this.result.pathLossExponent) > 0;
    },

    verdictType() {
      const worst = Number(this.result && this.result.worstErrorPercent);
      if (!isFinite(worst) || worst > 25) return "error";
      return worst > 10 ? "warning" : "success";
    },

    readerAlert() {
      if (this.readerLastSeen === null) {
        return { type: "info", message: "Checking reader…" };
      }

      return this.readerLastSeen
        ? { type: "success", message: "Reader active" }
        : { type: "warning", message: "No recent reads — is the reader running?" };
    },
  },

  watch: {
    points: {
      deep: true,
      handler() {
        this.saveDraft();
      },
    },
    lockedEpc() {
      this.saveDraft();
    },
  },

  methods: {
    async loadRooms() {
      this.loadingRooms = true;
      this.roomsError = "";

      try {
        const { data } = await api.get("/rooms/all");
        this.rooms = data || [];

        // A remembered room that has since been deleted must not stay selected.
        if (this.roomId && !this.rooms.some((r) => r.id === this.roomId)) {
          this.roomId = null;
        }
        if (!this.roomId && this.rooms.length === 1) {
          this.roomId = this.rooms[0].id;
        }
        if (this.roomId) {
          this.onRoomChanged();
        }
      } catch (error) {
        this.roomsError = this.describe(error, "Could not load the rooms.");
      } finally {
        this.loadingRooms = false;
      }
    },

    onRoomChanged() {
      writeStorage(ROOM_STORAGE_KEY, this.roomId);
      this.result = null;
      this.fitError = "";
      this.applyError = "";
      this.captureError = "";
      this.loadDraft();
      this.loadInForce();
      this.loadHistory();
    },

    async loadHistory() {
      try {
        const { data } = await api.get(`/rfid/calibration/rooms/${this.roomId}/history`);
        this.history = data || [];
      } catch (error) {
        this.history = [];
      }
    },

    async reapply(entry) {
      this.reapplyingId = entry.calibrationId;

      try {
        const { data } = await api.post(
          `/rfid/calibration/rooms/${this.roomId}/history/${entry.calibrationId}/reapply`
        );
        this.inForce = data;
        this.notify(`#${entry.calibrationId} is in force again`, "success");
        this.loadHistory();
      } catch (error) {
        this.notify(this.describe(error, "Could not apply that calibration again."), "error");
      } finally {
        this.reapplyingId = null;
      }
    },

    async loadInForce() {
      this.loadingInForce = true;

      try {
        const { data } = await api.get("/rfid/calibration", { params: { roomId: this.roomId } });
        this.inForce = data;
      } catch (error) {
        this.inForce = null;
        this.notify(this.describe(error, "Could not load the calibration in force."), "error");
      } finally {
        this.loadingInForce = false;
      }
    },

    // Same call as the Measure button on the scan page: the rangefinder answers GET /measure.
    async measure() {
      this.measuring = true;
      this.measureError = "";

      try {
        const response = await fetch(`${this.laserUrl}/measure`);
        const text = (await response.text()).trim();

        if (!response.ok) {
          throw new Error(text || `Laser device returned ${response.status}.`);
        }

        this.distance = text;
      } catch (error) {
        this.measureError =
          error && error.message
            ? error.message
            : "Could not reach the laser device — check its address in the Scan Product settings.";
      } finally {
        this.measuring = false;
      }
    },

    async capture() {
      this.capturing = true;
      this.captureError = "";

      try {
        // Looks back over reads already taken, so it returns at once rather than listening for 10 s.
        const { data } = await api.post("/rfid/calibration/capture", {
          distance: Number(this.distance),
          windowSeconds: CAPTURE_WINDOW_SECONDS,
          epc: this.lockedEpc || undefined,
        });

        // One point per distance: capturing again at a distance replaces the earlier take.
        this.points = this.points
          .filter((p) => p.distance !== data.distance)
          .concat([
            {
              distance: data.distance,
              rssi: data.rssi,
              readCount: data.readCount,
              rssiSpread: data.rssiSpread,
              warning: data.warning,
              epc: data.epc,
            },
          ]);

        if (!this.lockedEpc) this.lockedEpc = data.epc;

        // The fit no longer reflects the table.
        this.result = null;
        this.distance = "";
        this.notify(
          data.warning ? "Captured, with a warning" : `Captured RSSI ${this.fmt(data.rssi, 1)}`,
          data.warning ? "warning" : "success"
        );
      } catch (error) {
        this.captureError = this.describe(error, "Could not capture the point.");
      } finally {
        this.capturing = false;
      }
    },

    retake(point) {
      this.removePoint(point);
      this.distance = String(point.distance);
    },

    removePoint(point) {
      this.points = this.points.filter((p) => p !== point);
      this.result = null;
      if (this.points.length === 0) this.lockedEpc = "";
    },

    async fit() {
      this.fitting = true;
      this.fitError = "";
      this.result = null;

      try {
        const { data } = await api.post("/rfid/calibration/fit", {
          points: this.points.map((p) => ({ distance: p.distance, rssi: p.rssi })),
        });
        this.result = data;
      } catch (error) {
        this.fitError = this.describe(error, "Could not fit the points.");
      } finally {
        this.fitting = false;
      }
    },

    async apply() {
      this.confirmApply = false;
      this.applying = true;
      this.applyError = "";

      try {
        const { data } = await api.put(`/rfid/calibration/rooms/${this.roomId}`, {
          points: this.points.map((p) => ({ distance: p.distance, rssi: p.rssi })),
          notes: this.notes || undefined,
        });

        this.inForce = data;
        this.result = null;
        this.points = [];
        this.lockedEpc = "";
        this.notes = "";
        this.notify(`Applied to ${this.roomName}`, "success");
        this.loadHistory();
      } catch (error) {
        this.applyError = this.describe(error, "Could not apply the calibration.");
      } finally {
        this.applying = false;
      }
    },

    async reset() {
      this.confirmReset = false;

      try {
        const { data } = await api.delete(`/rfid/calibration/rooms/${this.roomId}`);
        this.inForce = data;
        this.notify(`${this.roomName} is back on the built-in calibration`, "info");
        this.loadHistory();
      } catch (error) {
        this.notify(this.describe(error, "Could not reset the calibration."), "error");
      }
    },

    async copySnippet() {
      try {
        await navigator.clipboard.writeText(this.result.calibrationPointsSnippet);
        this.notify("Copied", "success");
      } catch (error) {
        this.notify("Could not copy — select the text instead.", "error");
      }
    },

    // Points in progress are kept per room, so a reload or a trip to another page on the floor
    // does not throw away measurements that took minutes to take.
    loadDraft() {
      let draft = null;
      try {
        draft = JSON.parse(readStorage(DRAFT_STORAGE_PREFIX + this.roomId) || "null");
      } catch (e) {
        draft = null;
      }

      this.points = (draft && Array.isArray(draft.points)) ? draft.points : [];
      this.lockedEpc = (draft && draft.lockedEpc) || "";
    },

    saveDraft() {
      if (!this.roomId) return;

      writeStorage(
        DRAFT_STORAGE_PREFIX + this.roomId,
        this.points.length ? JSON.stringify({ points: this.points, lockedEpc: this.lockedEpc }) : null
      );
    },

    async pollReader() {
      try {
        const { data } = await api.get("/readings/tags/strongest", {
          params: { windowSeconds: 5, includeControlTags: true, minimumReadCount: 1 },
        });
        this.readerLastSeen = data.length > 0;
      } catch (error) {
        this.readerLastSeen = false;
      }
    },

    // The API serialises a degenerate fit's NaN/Infinity as strings, so everything goes through here.
    fmt(value, digits) {
      const number = Number(value);
      return isFinite(number) ? number.toFixed(digits) : "—";
    },

    formatDate(value) {
      return value ? new Date(value).toLocaleString() : "";
    },

    errorClass(errorPercent) {
      const error = Number(errorPercent);
      if (!isFinite(error) || error > 25) return "error--text";
      return error > 10 ? "warning--text" : "";
    },

    describe(error, fallback) {
      const data = error && error.response && error.response.data;
      return typeof data === "string" && data ? data : fallback;
    },

    notify(text, color) {
      this.snackbarText = text;
      this.snackbarColor = color;
      this.snackbar = true;
    },
  },

  mounted() {
    this.loadRooms();
    this.pollReader();
    this.readerPollId = setInterval(this.pollReader, 5000);
  },

  beforeDestroy() {
    clearInterval(this.readerPollId);
  },
};
</script>

<style scoped>
.snippet {
  font-size: 12px;
  white-space: pre;
  overflow-x: auto;
  background: rgba(0, 0, 0, 0.04);
  padding: 8px;
  border-radius: 4px;
}
</style>
