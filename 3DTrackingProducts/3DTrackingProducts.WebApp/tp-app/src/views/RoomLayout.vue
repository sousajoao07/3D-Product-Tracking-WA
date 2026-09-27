<template>
  <v-container fluid>
    <v-row class="align-center mb-2">
      <v-col cols="12" md="6">
        <div class="text-h5">Room Layout</div>
        <div class="text-subtitle-1 grey--text text--darken-1">
          Where each rack stands on the room floor.
        </div>
      </v-col>
      <v-col cols="12" md="6">
        <v-combobox
          v-model="roomSelected"
          :items="rooms"
          item-value="id"
          item-text="name"
          :return-object="true"
          label="Room"
          hide-details
          clearable
        ></v-combobox>
      </v-col>
    </v-row>

    <v-card v-if="selectedRoom">
      <v-card-title class="text-h6 primary white--text">
        <v-icon left color="white">mdi-floor-plan</v-icon>
        {{ selectedRoom.name }} — {{ selectedRoom.width }} × {{ selectedRoom.length }} m
        <v-spacer></v-spacer>
        <v-chip small color="white" text-color="primary">{{ racksInRoom.length }} racks</v-chip>
      </v-card-title>

      <v-card-text class="pa-4">
        <v-alert v-if="!racksInRoom.length" type="info" text class="mb-0">
          This room has no racks yet. Add one from the Racks page.
        </v-alert>

        <template v-else>
          <highcharts :options="chartOptions"></highcharts>
          <p class="text-caption grey--text text--darken-1 mt-2 mb-0">
            Click a rack to open its layout. Racks sitting at 0, 0 have no position set.
          </p>
        </template>
      </v-card-text>
    </v-card>

    <v-alert v-else type="info" text>Pick a room to see its floor plan.</v-alert>
  </v-container>
</template>

<script>
import api from "../services/api";

export default {
  name: "RoomLayoutView",

  data() {
    return {
      rooms: [],
      racks: [],
      roomSelected: null,
    };
  },

  computed: {
    selectedRoom() {
      return this.roomSelected || null;
    },

    racksInRoom() {
      if (!this.selectedRoom) return [];
      return this.racks.filter((rack) => rack.roomId === this.selectedRoom.id);
    },

    chartOptions() {
      const room = this.selectedRoom;
      const vm = this;

      return {
        chart: { type: "scatter", height: 460 },
        title: { text: null },
        credits: { enabled: false },
        legend: { enabled: false },
        xAxis: {
          title: { text: "X (m)" },
          min: 0,
          max: room ? room.width : 10,
          gridLineWidth: 1,
        },
        yAxis: {
          title: { text: "Y (m)" },
          min: 0,
          max: room ? room.length : 10,
        },
        tooltip: {
          headerFormat: "",
          pointFormat:
            "<b>{point.name}</b><br/>{point.columns}×{point.lines} matrix<br/>at {point.x}, {point.y} m",
        },
        plotOptions: {
          series: {
            cursor: "pointer",
            marker: { radius: 7, symbol: "square" },
            dataLabels: {
              enabled: true,
              format: "{point.name}",
              align: "left",
              verticalAlign: "middle",
              x: 8,
            },
            point: {
              events: {
                click() {
                  vm.openRack(this.rackId);
                },
              },
            },
          },
        },
        series: [
          {
            name: "Racks",
            color: "#1976d2",
            data: this.racksInRoom.map((rack) => ({
              x: Number(rack.positionX) || 0,
              y: Number(rack.positionY) || 0,
              name: rack.name,
              rackId: rack.id,
              lines: rack.lines,
              columns: rack.columns,
            })),
          },
        ],
      };
    },
  },

  methods: {
    getRooms() {
      api
        .get("/rooms/all", { timeout: 5000 })
        .then((response) => {
          this.rooms = response.data;
        })
        .catch((error) => console.error(error));
    },

    getRacks() {
      api
        .get("/racks", { timeout: 5000 })
        .then((response) => {
          this.racks = Array.isArray(response.data) ? response.data : [];
        })
        .catch((error) => console.error(error));
    },

    openRack(rackId) {
      if (rackId != null) {
        this.$router.push({ name: "Rack Layout", params: { rackId } });
      }
    },
  },

  mounted() {
    this.getRooms();
    this.getRacks();
  },
};
</script>
