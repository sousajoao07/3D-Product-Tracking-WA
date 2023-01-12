<template>
  <v-app id="inspire">
    <v-navigation-drawer v-model="drawer" app dark color="primary">
      <v-list-item @click="goTo('Dashboard')">
        <v-list-item-content>
          <v-list-item-title class="text-h6" v-text="title"></v-list-item-title>
          <v-list-item-subtitle> {{ subtitle }}</v-list-item-subtitle>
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
      <v-menu
        v-model="menu"
        :close-on-content-click="false"
        :nudge-width="200"
        offset-x
      >
        <template v-slot:activator="{ on, attrs }">
          <v-btn color="primary" dark v-bind="attrs" v-on="on">
            <v-icon>mdi-account</v-icon>
          </v-btn>
        </template>

        <v-card>
          <v-list>
            <v-list-item>
              <v-icon>mdi-account</v-icon>
              <v-divider class="mx-3" inset vertical></v-divider>
              <v-list-item-content>
                <v-list-item-title>{{ username }}</v-list-item-title>
                <v-list-item-subtitle>Role: Admin</v-list-item-subtitle>
              </v-list-item-content>
            </v-list-item>
          </v-list>

          <v-divider></v-divider>

          <v-card-actions>
            <v-spacer></v-spacer>
            <v-btn text @click="menu = false"> Cancel </v-btn>
            <v-btn color="primary" text @click="logout"> Logout </v-btn>
          </v-card-actions>
        </v-card>
      </v-menu>
    </v-app-bar>
    <v-main style="padding: 64px 0px 0px">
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

  data: () => ({
    showUserInfo: false,
    drawer: null,
    showNavbar: false,
    colapseIbScroll: true,
    title: "3D Tracking App",
    subtitle: "IPLeiria",
    modules: ["Users", "Tags", "2DPosition", "3DPosition"],
    username: "",
    menu: false
  }),

  methods: {
    logout() {
      this.$store.commit("clearUserAndToken");
      this.$router.push("/login");
    },

    goTo(name) {
      if (this.$route.name !== name) this.$router.push({ name: name });
    },

    showModal() {
      this.showUserInfo = true;
    },
  },
  mounted() {
    var user = this.$store.getters.getAuthUser;
    this.username = user.name;
  },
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