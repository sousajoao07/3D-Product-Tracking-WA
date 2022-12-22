<template>
  <v-app id="inspire">
    <v-navigation-drawer
      v-model="drawer"
      app
      dark
      color="primary" 
    >
      <v-list-item @click="goTo('Dashboard')">
        <v-list-item-content>
          <v-list-item-title class="text-h6" v-text="title"></v-list-item-title>
          <v-list-item-subtitle v-text="'User: ' + subtitle"> </v-list-item-subtitle>
        </v-list-item-content>
      </v-list-item>
      <v-divider></v-divider>

      <v-list>
        <v-list-item-group>
          <v-list-item
            v-for="m in modules"
            :key="m"
            link
            @click="goTo(m)"
            :class="m === $route.name ? 'v-list-item--active' : ''"
          >
            <v-list-item-content>
              <v-list-item-title v-text="m"></v-list-item-title>
            </v-list-item-content>
          </v-list-item>
        </v-list-item-group>
      </v-list>
    </v-navigation-drawer>

    <v-app-bar app elevation="6">
      <v-app-bar-nav-icon @click="drawer = !drawer"></v-app-bar-nav-icon>
      <v-toolbar-title>{{ title }}</v-toolbar-title>
      <v-spacer></v-spacer>
      <v-btn icon @click="logout">
        <v-icon>mdi-account-remove</v-icon>
      </v-btn>
    </v-app-bar>
    <v-main style="padding: 64px 0px 0px;">
      <v-container>
        <v-layout>
          <v-flex>
            <router-view v-slot="{ Component }">
            <transition name="slide" mode="out-in">
              <component :is="Component"></component>
            </transition>
          </router-view>
          </v-flex>
        </v-layout>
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
    subtitle: "",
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

  mounted(){
      var authUser = this.$store.getters.getAuthUser;
      console.log(authUser)
      this.subtitle = authUser.name;
  }
};
</script>
<style lang="css">
.slide-enter-active,
.slide-leave-active {
  transition: opacity 0.5s, transform 0.5s;
}

.slide-enter-from,
.slide-leave-to {
  opacity: 0;
  transform: translateX(-30%);
}
</style>