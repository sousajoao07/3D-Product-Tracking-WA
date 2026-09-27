<template>
  <v-container class="pa-2" fluid>
    <!-- Reader status: without reads landing, nothing below can work, so it is stated up front. -->
    <v-alert :type="readerAlert.type" dense text class="mb-3">
      <div class="d-flex align-center">
        <span>{{ readerAlert.message }}</span>
        <v-spacer></v-spacer>
        <v-btn icon small @click="showSettings = true" title="Server address">
          <v-icon small>mdi-cog</v-icon>
        </v-btn>
      </div>
    </v-alert>

    <v-stepper v-model="step" vertical class="elevation-2">
      <!-- ── Step 1: which slot are we standing at ─────────────────────────── -->
      <v-stepper-step :complete="step > 1" step="1" :editable="step > 1">
        Position
        <small v-if="position">{{ positionLabel }}</small>
      </v-stepper-step>

      <v-stepper-content step="1">
        <p class="text-body-2 grey--text text--darken-1">
          Aim the antenna at the control tag on the floor for this rack slot.
        </p>

        <v-btn block x-large color="primary" :loading="loadingControlTag" @click="readControlTag">
          <v-icon left>mdi-crosshairs-gps</v-icon>
          Read control tag
        </v-btn>

        <v-alert v-if="controlTagError" type="error" dense text class="mt-3 mb-0">
          {{ controlTagError }}
        </v-alert>

        <v-card v-if="position" outlined class="mt-3">
          <v-card-text class="pb-2">
            <div class="text-h6">{{ position.rack.name }}</div>
            <div class="text-subtitle-1">Line {{ position.line }} · Column {{ position.column }}</div>
            <div class="text-caption grey--text">{{ position.rack.room }} — {{ position.epc }}</div>
          </v-card-text>
          <v-card-actions>
            <v-btn text @click="resetAll">Change</v-btn>
            <v-spacer></v-spacer>
            <v-btn color="primary" @click="step = 2">Continue</v-btn>
          </v-card-actions>
        </v-card>
      </v-stepper-content>

      <!-- ── Step 2: which product is being stored there ───────────────────── -->
      <v-stepper-step :complete="step > 2" step="2" :editable="!!position">
        Product
        <small v-if="chosenTag">{{ labelWithEpc(chosenTag) }}</small>
      </v-stepper-step>

      <v-stepper-content step="2">
        <p class="text-body-2 grey--text text--darken-1">
          Aim at the product, then
          <template v-if="laserConfigured">measure — or enter the distance by hand.</template>
          <template v-else>enter the distance the laser measured.</template>
        </p>

        <div class="d-flex align-start mb-3" style="gap: 8px">
          <v-text-field
            v-model="laserDistance"
            type="number"
            step="0.01"
            min="0"
            label="Laser distance (m)"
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

        <v-alert v-if="measureError" type="error" dense text class="mb-3">
          {{ measureError }}
        </v-alert>

        <v-btn
          block
          x-large
          color="primary"
          :loading="loadingMatch"
          :disabled="!laserDistance || Number(laserDistance) <= 0"
          @click="identifyProduct"
        >
          <v-icon left>mdi-tag-search</v-icon>
          Identify product
        </v-btn>

        <v-alert v-if="matchError" type="error" dense text class="mt-3 mb-0">
          {{ matchError }}
        </v-alert>

        <!-- The match plus every candidate, so a doubtful call can be overridden rather than
             silently accepted. -->
        <template v-if="candidates.length">
          <v-alert v-if="lowConfidence" type="warning" dense text class="mt-3 mb-2">
            Close call between candidates — aim again, or pick one below.
          </v-alert>

          <v-list dense class="mt-2">
            <v-list-item-group v-model="chosenIndex" color="primary" mandatory>
              <v-list-item v-for="(candidate, index) in candidates" :key="candidate.epc">
                <v-list-item-content>
                  <!-- The product name leads: EPCs here differ only in their last characters,
                       which is unreadable at arm's length on a handheld. -->
                  <v-list-item-title>
                    {{ label(candidate) }}
                    <v-chip v-if="index === 0 && match" x-small color="primary" class="ml-1">best</v-chip>
                  </v-list-item-title>
                  <v-list-item-subtitle>
                    {{ candidate.estimatedDistance.toFixed(2) }} m ·
                    RSSI {{ candidate.medianRssi }} ·
                    {{ candidate.readCount }} reads
                  </v-list-item-subtitle>
                  <v-list-item-subtitle v-if="candidate.description" class="text-caption">
                    {{ candidate.epc }}
                  </v-list-item-subtitle>
                </v-list-item-content>
                <v-list-item-action v-if="index === 0 && match">
                  <span class="text-caption">{{ (confidence * 100).toFixed(0) }}%</span>
                </v-list-item-action>
              </v-list-item>
            </v-list-item-group>
          </v-list>

          <v-btn block color="primary" class="mt-2" :disabled="!chosenTag" @click="step = 3">
            Continue
          </v-btn>
        </template>
      </v-stepper-content>

      <!-- ── Step 3: confirm and store ─────────────────────────────────────── -->
      <v-stepper-step step="3" :editable="!!chosenTag">Confirm</v-stepper-step>

      <v-stepper-content step="3">
        <v-simple-table v-if="chosenTag && position" dense class="mb-3">
          <tbody>
            <tr><td class="grey--text">Rack</td><td>{{ position.rack.name }}</td></tr>
            <tr><td class="grey--text">Slot</td><td>Line {{ position.line }} · Column {{ position.column }}</td></tr>
            <tr><td class="grey--text">Control tag</td><td class="text-caption">{{ position.epc }}</td></tr>
            <tr>
              <td class="grey--text">Product</td>
              <td>
                {{ label(chosenTag) }}
                <div v-if="chosenTag.description" class="text-caption grey--text">{{ chosenTag.epc }}</div>
              </td>
            </tr>
            <tr><td class="grey--text">Distance</td><td>{{ Number(laserDistance).toFixed(2) }} m</td></tr>
          </tbody>
        </v-simple-table>

        <v-btn block x-large color="success" :loading="saving" @click="save">
          <v-icon left>mdi-content-save</v-icon>
          Store product
        </v-btn>

        <v-alert v-if="saveError" type="error" dense text class="mt-3 mb-0">{{ saveError }}</v-alert>

        <v-btn text block class="mt-2" @click="step = 2">Back</v-btn>
      </v-stepper-content>
    </v-stepper>

    <!-- Server address: the device has to be told where the API lives. -->
    <v-dialog v-model="showSettings" max-width="420">
      <v-card>
        <v-card-title class="text-h6">Server address</v-card-title>
        <v-card-text>
          <v-text-field
            v-model="baseUrlDraft"
            label="API base URL"
            placeholder="http://192.168.1.10:5115"
            hint="The address of the API as reachable from this device."
            persistent-hint
            outlined
          ></v-text-field>
          <v-text-field
            v-model="laserUrlDraft"
            label="Laser device URL (optional)"
            placeholder="http://192.168.1.11"
            hint="The Arduino rangefinder, for the Measure button. Leave blank to type distances by hand."
            persistent-hint
            outlined
            class="mt-4"
          ></v-text-field>
        </v-card-text>
        <v-card-actions>
          <v-spacer></v-spacer>
          <v-btn text @click="showSettings = false">Cancel</v-btn>
          <v-btn color="primary" text @click="saveBaseUrl">Save</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Aiming a directional antenna is easy to get wrong, so the last scan stays undoable. -->
    <v-snackbar v-model="snackbar" :color="snackbarColor" top timeout="6000">
      {{ snackbarText }}
      <template v-slot:action="{ attrs }">
        <v-btn v-if="lastRegistrationId" text v-bind="attrs" @click="undoLast">Undo</v-btn>
      </template>
    </v-snackbar>
  </v-container>
</template>

<script>
import api, {
  getApiBaseUrl,
  setApiBaseUrl,
  getLaserBaseUrl,
  setLaserBaseUrl,
} from "../services/api";

// Below this the winner barely beat the runner-up, so the operator is asked rather than told.
const LOW_CONFIDENCE = 0.3;

export default {
  name: "ScanProduct",

  data() {
    return {
      step: 1,

      position: null,
      controlTagError: "",
      loadingControlTag: false,
      // Timestamp of the step 1 control-tag read. The product match starts its window here so
      // reads taken while the antenna still pointed at the floor do not skew it.
      controlTagLastSeen: null,

      laserDistance: "",
      match: null,
      candidates: [],
      confidence: 0,
      chosenIndex: 0,
      matchError: "",
      loadingMatch: false,

      laserUrl: getLaserBaseUrl(),
      measuring: false,
      measureError: "",

      saving: false,
      saveError: "",
      lastRegistrationId: null,

      readerLastSeen: null,
      readerPollId: null,

      showSettings: false,
      baseUrlDraft: getApiBaseUrl(),
      laserUrlDraft: getLaserBaseUrl(),

      snackbar: false,
      snackbarText: "",
      snackbarColor: "success",
    };
  },

  computed: {
    positionLabel() {
      return this.position
        ? `${this.position.rack.name} · L${this.position.line} C${this.position.column}`
        : "";
    },

    chosenTag() {
      return this.candidates[this.chosenIndex] || null;
    },

    lowConfidence() {
      return !!this.match && this.confidence < LOW_CONFIDENCE;
    },

    laserConfigured() {
      return !!this.laserUrl;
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

  methods: {
    // How a tag is written out for the operator: the registered description, falling back to the
    // EPC for a tag that has none, so a row is never blank.
    label(tag) {
      if (!tag) return "";
      return tag.description || tag.epc;
    },

    // Both identifiers on one line, for the places with no room to stack them. The EPC alone
    // when the tag has no description, so it is never written out twice.
    labelWithEpc(tag) {
      if (!tag) return "";
      return tag.description ? `${tag.description} — ${tag.epc}` : tag.epc;
    },

    async readControlTag() {
      this.loadingControlTag = true;
      this.controlTagError = "";
      this.position = null;
      this.controlTagLastSeen = null;

      try {
        const reading = await api.get("/readings/controlTags/strongest", {
          params: { windowSeconds: 5 },
        });

        const position = await api.get(`/rackPositions/controlTags/${reading.data.epc}`);
        this.position = position.data;
        this.controlTagLastSeen = reading.data.lastSeen;
        this.step = 2;
      } catch (error) {
        this.controlTagError = this.describe(
          error,
          "No control tag detected. Aim at the tag on the floor and try again."
        );
      } finally {
        this.loadingControlTag = false;
      }
    },

    // Pulls the distance straight off the Arduino rangefinder so it is measured, not typed.
    // The device is a separate host on the LAN; its address is set in the settings dialog.
    async measure() {
      this.measuring = true;
      this.measureError = "";

      try {
        const response = await fetch(`${this.laserUrl}/measure`);
        const text = (await response.text()).trim();

        if (!response.ok) {
          throw new Error(text || `Laser device returned ${response.status}.`);
        }

        this.laserDistance = text;
      } catch (error) {
        this.measureError =
          error && error.message
            ? error.message
            : "Could not reach the laser device — check its address in settings.";
      } finally {
        this.measuring = false;
      }
    },

    async identifyProduct() {
      this.loadingMatch = true;
      this.matchError = "";
      this.match = null;
      this.candidates = [];

      try {
        const { data } = await api.post("/readings/match", {
          laserDistance: Number(this.laserDistance),
          windowSeconds: 5,
          // Only reads taken after step 1 finished — see controlTagLastSeen.
          since: this.controlTagLastSeen || undefined,
          // Candidate distances use the calibration of the room this slot is in, when it has one.
          roomId: (this.position && this.position.rack && this.position.rack.roomId) || undefined,
        });

        this.match = data.match;
        this.candidates = data.candidates || [];
        this.confidence = data.confidence || 0;
        this.chosenIndex = 0;

        if (!this.candidates.length) {
          this.matchError = "No tags heard. Aim at the product and try again.";
        } else if (!this.match) {
          this.matchError =
            "Nothing was found at that distance. Check the laser reading, or pick a candidate below.";
        }
      } catch (error) {
        this.matchError = this.describe(error, "Could not identify the product.");
      } finally {
        this.loadingMatch = false;
      }
    },

    async save() {
      this.saving = true;
      this.saveError = "";

      try {
        const { data } = await api.post("/rackPositions/tags", {
          controlTagEpc: this.position.epc,
          tagEpc: this.chosenTag.epc,
          distance: Number(this.laserDistance),
        });

        this.lastRegistrationId = data.id;
        this.notify(`Stored at ${this.positionLabel}`, "success");
        this.resetForNextProduct();
      } catch (error) {
        this.saveError = this.describe(error, "Could not store the product.");
      } finally {
        this.saving = false;
      }
    },

    // The operator usually stores several products into the same slot, so the position is kept.
    // The step 1 timestamp is dropped though: from here on the antenna only ever points at boxes,
    // so there is no floor contamination for the plain window to exclude.
    resetForNextProduct() {
      this.laserDistance = "";
      this.match = null;
      this.candidates = [];
      this.confidence = 0;
      this.chosenIndex = 0;
      this.matchError = "";
      this.measureError = "";
      this.controlTagLastSeen = null;
      this.step = 2;
    },

    resetAll() {
      this.position = null;
      this.controlTagError = "";
      this.resetForNextProduct();
      this.step = 1;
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

    async undoLast() {
      const id = this.lastRegistrationId;
      this.lastRegistrationId = null;

      try {
        await api.delete(`/rackPositions/tags/${id}`);
        this.notify("Registration undone", "info");
      } catch (error) {
        this.notify(this.describe(error, "Could not undo the registration."), "error");
      }
    },

    saveBaseUrl() {
      setApiBaseUrl(this.baseUrlDraft);
      setLaserBaseUrl(this.laserUrlDraft);
      this.baseUrlDraft = getApiBaseUrl();
      this.laserUrlDraft = getLaserBaseUrl();
      this.laserUrl = getLaserBaseUrl();
      this.showSettings = false;
      this.notify(`Server set to ${this.baseUrlDraft}`, "success");
      this.pollReader();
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
    this.pollReader();
    this.readerPollId = setInterval(this.pollReader, 5000);
  },

  beforeDestroy() {
    clearInterval(this.readerPollId);
  },
};
</script>
