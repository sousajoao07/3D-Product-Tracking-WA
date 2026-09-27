<template>
  <v-container>
    <v-row>
      <v-dialog v-model="dialog" @input="onDialogChange" max-width="500px">
        <template v-slot:activator="{ on, attrs }">
          <v-btn class="mx-2" fab dark color="primary" v-bind="attrs" v-on="on">
            <v-icon dark>
              mdi-plus
            </v-icon>
          </v-btn>
        </template>
        <v-form ref="form" v-model="valid" @submit.prevent="save" lazy-validation>
          <v-card>
            <v-card-title>
              <span class="text-h5">{{ formTitle }}</span>
            </v-card-title>
            <v-card-text>
              <v-text-field v-model="position.line" type="number" label="Line"></v-text-field>

              <v-text-field v-model="position.column" type="number" label="Column"></v-text-field>

              <v-text-field v-model="position.distance" type="number" step="0.1" label="Distance"></v-text-field>

              <v-combobox v-model="tagSelected" v-if="editedIndex === -1" :items="tags" item-value="id" item-text="epc"
                :return-object="true" label="Control Tags" clearable></v-combobox>
              <v-card-actions>
                <v-spacer></v-spacer>
                <v-btn color="primary" text @click="closeDialog"> Cancel </v-btn>
                <v-btn color="primary" text type="submit"> Save </v-btn>
              </v-card-actions>
            </v-card-text>
          </v-card>
        </v-form>
      </v-dialog>
    </v-row>
    <v-row>
      <v-col cols="10" md="4" v-for="position in positions" :key="position.id">
        <v-card class="mb-2" elevation="5">
          <v-card-title>
            Position
          </v-card-title>
          <v-card-subtitle>
            Rack Name: {{ position.rack.name }}
          </v-card-subtitle>
          <v-card-text>
            <strong>Line:</strong> {{ position.line }}
            <strong>Column:</strong> {{ position.column }}
            <strong>Distance:</strong> {{ position.distance }}
          </v-card-text>
          <v-card-text>
            <strong>Tag EPC:</strong> {{ position.epc || 'N/A' }}
          </v-card-text>
          <!-- <v-card-text>
            <strong>Tags:</strong>
            <v-chip
              v-for="tag in position.rackPositionsTags"
              :key="tag.rackPositionId"
              class="ma-1"
              color="primary"
              text-color="white"
              label
            >
              {{ tag.tagEpc }}
            </v-chip>
          </v-card-text> -->
          <v-card-actions>
            <v-btn dark color="black" @click="editPosition(position)">
              <v-icon dark left>
                mdi-cog
              </v-icon>
              Manage Position
            </v-btn>
            <v-spacer></v-spacer>
            <v-btn icon color="error" @click="deletePosition(position)">
              <v-icon>mdi-delete</v-icon>
            </v-btn>
          </v-card-actions>
        </v-card>
      </v-col>
    </v-row>

    <v-dialog v-model="dialogDelete" max-width="400px">
      <v-card>
        <v-card-title class="text-h6">Delete this position?</v-card-title>
        <v-card-text v-if="positionToDelete && positionToDelete.epc">
          This frees the slot from control tag <strong>{{ positionToDelete.epc }}</strong>.
        </v-card-text>
        <v-card-actions>
          <v-spacer></v-spacer>
          <v-btn text @click="dialogDelete = false; positionToDelete = null">Cancel</v-btn>
          <v-btn color="error" text @click="deletePositionConfirm">Delete</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <v-snackbar v-model="snackbar" top right color="error" timeout="5000" elevation="6">
      {{ errorMessage }}
      <template v-slot:action="{ attrs }">
        <v-btn text v-bind="attrs" @click="snackbar = false"> <v-icon>
            mdi-close
          </v-icon></v-btn>
      </template>
    </v-snackbar>
  </v-container>
</template>

<script>
import { defineComponent } from 'vue'
import api from "../services/api"

export default defineComponent({
  name: 'RackPositionsView',
  data() {
    return {
      snackbar: false,
      errorMessage: "",
      dialog: false,
      dialogDelete: false,
      positionToDelete: null,
      valid: true,
      rackId: "",
      tagSelected: null,
      tags: [],
      editedIndex: -1,
      editedPosition: {},
      positions: [],
      defaultPosition: {},
      position: {
        line: "",
        column: "",
        rackId: "",
        epc: "",
        distance: "",
        rackPositionsTags: []
      }
    }
  },

  methods: {
    async addPosition() {
      if (!this.tagSelected?.epc) {
        this.showError("Pick a control tag for this position.");
        return;
      }

      this.position.rackId = this.rackId;
      this.position.epc = this.tagSelected.epc;
      api.post("/rackPositions", this.position)
        .then(() => {
          this.refresh();
          this.closeDialog();
        })
        .catch((error) => {
          console.error(error);
          this.showError(this.describe(error, "Error creating position"));

        })
    },

    async updatePosition(){
      let positionId = this.position.id
      const updatedPosition = {
         line: this.position.line,
         column: this.position.column,
         distance: this.position.distance
      }
      api.put(`/rackPositions/${positionId}`, updatedPosition)
        .then(() => {
          this.refresh();
          this.closeDialog();
        })
        .catch((error) => {
          console.error(error);
          this.showError(this.describe(error, "Error updating position"));

        })
    },

    async loadPositions() {
      api.get(`/rackPositions/${this.rackId}`, { timeout: 5000 })
        .then((response) => {
          console.log(response.data);
          this.positions = response.data;
        })
        .catch((error) => {
          console.log(error);

        });
    },

    async getControlTags() {
      api.get("/controlTag/available", { timeout: 5000 })
        .then((response) => {
          console.log(response.data);
          this.tags = response.data;
        })
        .catch((error) => {
          console.log(error);
        });
    },

    // "available" means "not bound to any position yet", so the list goes stale as soon as a
    // position is created or deleted - a control tag freed by a delete has to come back in the
    // dropdown without a page reload.
    refresh() {
      this.loadPositions();
      this.getControlTags();
    },

    describe(error, fallback) {
      const data = error && error.response && error.response.data;
      return typeof data === "string" && data ? data : fallback;
    },

    editPosition(position) {
          this.editedIndex = this.positions.indexOf(position)
          this.position = structuredClone(position);
          this.dialog = true;
      },

    deletePosition(position) {
      this.positionToDelete = position;
      this.dialogDelete = true;
    },

    deletePositionConfirm() {
      const positionId = this.positionToDelete?.id;
      api.delete(`/rackPositions/${positionId}`)
        .then(() => {
          this.dialogDelete = false;
          this.positionToDelete = null;
          this.refresh();
        })
        .catch((error) => {
          console.error(error);
          this.dialogDelete = false;
          this.showError(this.describe(error, "Error deleting position"));
        });
    },

    save() {
      this.editedIndex === -1 ? this.addPosition() : this.updatePosition();
    },

    closeDialog() {
      this.dialog = false;
      this.tagSelected = null;
      this.$nextTick(() => {
        this.position = structuredClone(this.defaultPosition);
        this.editedIndex = -1;
      });
    },

    showError(msg) {
      this.errorMessage = msg;

      // reset the snackbar so it shows again
      this.snackbar = false;
      this.$nextTick(() => {
        this.snackbar = true;
      });
    },

    onDialogChange(isVisible) {
       if (!isVisible) { 
      this.closeDialog();
    }
  }
  },
  computed: {
    formTitle() {
      return this.editedIndex === -1 ? "New Position" : "Edit Position";
    }
  },
  mounted() {
    this.rackId = this.$route.params.rackId;
    this.loadPositions(this.rackId);
    this.getControlTags();
  },
})
</script>
