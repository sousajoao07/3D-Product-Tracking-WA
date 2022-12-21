<template>
  <v-app>
    <v-navigation-drawer
      v-model="drawer"
      app
      dark
      color="primary"
      v-if="isAuthenticated"
    >
      <v-list-item href="/">
        <v-list-item-content>
          <v-list-item-title class="text-h6" v-text="title"></v-list-item-title>
          <v-list-item-subtitle v-text="subtitle"> </v-list-item-subtitle>
        </v-list-item-content>
      </v-list-item>
      <v-divider></v-divider>

      <v-list>
        <v-list-item-group>
          <v-list-item v-for="m in modules" :key="m" link @click="goTo(m)" :class="m===$route.name ? 'v-list-item--active' : '' ">
            <v-list-item-content>
              <v-list-item-title
                v-text="m"
              ></v-list-item-title>
            </v-list-item-content>
          </v-list-item>
        </v-list-item-group>
      </v-list>
    </v-navigation-drawer>

    <v-app-bar app elevation="6" v-if="isAuthenticated">
      <v-app-bar-nav-icon @click="drawer = !drawer"></v-app-bar-nav-icon>
      <v-toolbar-title>{{ title }}</v-toolbar-title>
      <v-spacer></v-spacer>
      <v-btn icon @click="logout">
        <v-icon>mdi-account-remove</v-icon>
      </v-btn>
    </v-app-bar>
    <v-main>
      <v-container>
        <router-view></router-view>
      </v-container>
    </v-main>
  </v-app>
</template>

<script>
export default {
  name: "App",

  components: {},

  data: () => ({
    drawer: null,
    showNavbar: false,
    colapseIbScroll: true,
    title: "3D Tracking App",
    subtitle: "Produto IPLeiria",
    modules: ["Users", "Tags"],
  }),

  methods: {
    logout() {
      this.$store.commit("clearUserAndToken");
      this.$router.push({ name: "Login" });
    },

    goTo(name) {
      if (this.$route.name !== name) this.$router.push({ name: name });
    },
  },

  computed: {
    isAuthenticated() {
      console.log(this.$store.getters.isAuthenticated);
      return this.$store.getters.isAuthenticated;
    },
  },
};
</script>