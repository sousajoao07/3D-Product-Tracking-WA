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
            Line: {{ position.line }}
            Column: {{ position.column }}
            Distance: {{ position.distance }}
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
            <v-btn block dark color="black" @click="editPosition(position)">
              <v-icon dark left>   
                mdi-cog
              </v-icon>
              Manage Position
            </v-btn>
          </v-card-actions>
        </v-card>
      </v-col>
    </v-row>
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
  name: 'RackPositions',
  data() {
    return {
      snackbar: false,
      errorMessage: "",
      dialog: false,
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
      this.position.rackId = this.rackId;
      this.position.epc = this.tagSelected?.epc;
      api.post("/rackPositions", this.position)
        .then(() => {
          this.loadPositions();
          this.closeDialog();
        })
        .catch((error) => {
          console.error(error);
          this.showError("Error creating position");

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
          this.loadPositions();
          this.closeDialog();
        })
        .catch((error) => {
          console.error(error);
          this.showError("Error creating position");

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
    
    editPosition(position) {
          this.editedIndex = this.positions.indexOf(position)
          this.position = structuredClone(position);
          this.dialog = true;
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
