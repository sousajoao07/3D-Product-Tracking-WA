<template>
  <div>
    <v-row>
      <v-col v-for="card in cards" :key="card.title" cols="12" sm="6" md="4" lg="3">
        <!-- Each card opens the page it counts, so the dashboard is a way in and not just a
             read-out. -->
        <v-card shaped dark :color="card.color" elevation="20" @click="goTo(card.route)">
          <v-card-title>
            <v-icon left dark>{{ card.icon }}</v-icon>
            {{ card.title }}
          </v-card-title>
          <v-card-subtitle>{{ card.subtitle }}</v-card-subtitle>
          <v-card-text>
            <v-progress-circular v-if="loading" indeterminate size="28" width="3" color="white" />
            <p v-else class="text-h3 mb-0">{{ card.value === null ? "—" : card.value }}</p>
          </v-card-text>
        </v-card>
      </v-col>
    </v-row>

    <!-- A count that could not be fetched shows as "—" rather than 0: an empty table and an
         unreachable API must not look the same. -->
    <v-alert v-if="failed.length" type="warning" dense text class="mt-2">
      Could not read: {{ failed.join(", ") }}. Check that the API is reachable.
    </v-alert>
  </div>
</template>

<script>
import api from "../services/api";

export default {
  name: "MyDashboard",

  data: () => ({
    loading: true,
    counts: {
      controlTags: null,
      tags: null,
      racks: null,
      rooms: null,
      productsPlaced: null,
      registrations: null,
    },
    failed: [],
  }),

  computed: {
    cards() {
      return [
        {
          title: "Control Tags",
          subtitle: "Marking rack positions",
          icon: "mdi-tag-multiple",
          color: "primary",
          value: this.counts.controlTags,
          route: "Control Tags",
        },
        {
          title: "Product Tags",
          subtitle: "Registered products",
          icon: "mdi-package-variant-closed",
          color: "teal darken-2",
          value: this.counts.tags,
          route: "Tags",
        },
        {
          title: "Racks",
          subtitle: "Storage structures",
          icon: "mdi-bookshelf",
          color: "indigo darken-2",
          value: this.counts.racks,
          route: "Racks",
        },
        {
          title: "Rooms",
          subtitle: "Mapped spaces",
          icon: "mdi-domain",
          color: "blue-grey darken-2",
          value: this.counts.rooms,
          route: "Rooms",
        },
        {
          title: "Products Placed",
          // A product re-scanned at the same slot adds a registration but not a product, so the
          // two numbers are shown together rather than one standing in for the other.
          subtitle:
            this.counts.registrations === null
              ? "With a position on record"
              : `In ${this.counts.registrations} registration${this.counts.registrations === 1 ? "" : "s"}`,
          icon: "mdi-map-marker-check",
          color: "deep-orange darken-3",
          value: this.counts.productsPlaced,
          route: "Tag Positions",
        },
      ];
    },
  },

  methods: {
    // Counted from the list endpoints rather than a dedicated count API: the lists are small
    // (tags, racks and rooms are configuration, not readings) and this needs no server change.
    count(key, url, label) {
      return api
        .get(url, { timeout: 5000 })
        .then((response) => {
          this.counts[key] = Array.isArray(response.data) ? response.data.length : 0;
        })
        .catch((error) => {
          console.log(`Could not count ${label}:`, error);
          this.failed.push(label);
        });
    },

    // One request for both numbers: the API counts distinct products server-side, since counting
    // them here would mean pulling every registration just to deduplicate it.
    countPlaced() {
      return api
        .get("/rackPositions/tags/summary", { timeout: 5000 })
        .then((response) => {
          this.counts.productsPlaced = response.data.productsPlaced;
          this.counts.registrations = response.data.registrations;
        })
        .catch((error) => {
          console.log("Could not count placed products:", error);
          this.failed.push("placed products");
        });
    },

    load() {
      this.failed = [];
      this.loading = true;

      // One failure must not blank the other three, so they are awaited together but handled
      // individually.
      Promise.all([
        this.count("controlTags", "/controlTag/all", "control tags"),
        this.count("tags", "/tags/all", "product tags"),
        this.count("racks", "/racks", "racks"),
        this.count("rooms", "/rooms/all", "rooms"),
        this.countPlaced(),
      ]).then(() => {
        this.loading = false;
      });
    },

    goTo(routeName) {
      if (this.$route.name !== routeName) {
        this.$router.push({ name: routeName });
      }
    },
  },

  mounted() {
    this.load();
  },
};
</script>
