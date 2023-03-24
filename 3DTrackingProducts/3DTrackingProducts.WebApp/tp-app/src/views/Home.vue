<template>
  <v-app id="inspire">
    <v-navigation-drawer v-model="drawer" app dark color="primary">
      <v-list-item @click="goTo(['Dashboard'])">
        <v-list-item-content>
          <v-list-item-title class="text-h6" v-text="title"></v-list-item-title>
          <v-list-item-subtitle> {{ subtitle }}</v-list-item-subtitle>
        </v-list-item-content>
      </v-list-item>
      <v-divider></v-divider>
      <v-treeview activatable :items="modules" color="white" item-key="name" v-model="tree" @update:active="goTo"> 
      <template v-slot:prepend="{ item, active }">
        <div @click="active ? $event.stopPropagation() : null" style="margin:-1px;padding:1px"> 
            <v-hover>
          <v-icon v-if="item.children" :color="active ? 'primary' : '' ">
            {{item.children.icon}}
          </v-icon>
          <v-icon v-else :color="active ? 'primary' : ''">
            {{item.icon}}
          </v-icon>
            </v-hover>
        </div>
      </template>
      <template v-slot:label="{ item, active }">
        <div @click="active ? $event.stopPropagation() : null" style="width:100%;margin:-5px;padding:5px">
          {{ item.name }}
        </div>
      </template>
    </v-treeview>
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
    modules: [
      {
        id: 1,
        name: "Users Management", 
        children:[
        {
            id: 2,
            name: "Users",
            icon:"mdi-account-multiple"}
        ]
      },
      {
        id: 3,
        name: "Tags Management",
        children:[
          { id: 4, name: "Tags" , icon:"mdi-tag"},
          { id: 5, name: "Categories", icon:"mdi-shape" },
          { id: 6, name: "Logs", icon:"mdi-math-log" },
          { id: 7, name: "Rooms", icon:"mdi mdi-domain"}
        ],
      },
      {
        id: 8,
        name: "Tracking",
        children:[
          { id: 9,name: "2DPosition", icon:"mdi-radar" },
          { id: 10, name: "3DPosition", icon:"mdi-radar" },
        ],
      },
    ],
    tree:[],
    username: "",
    menu: false,
    routeNames: []
  }),

  methods: {
    logout() {
      this.$store.commit("clearUserAndToken");
      this.$router.push("/login");
    },

    goTo(array) {
        var routeName = array[0];
      if (this.$route.name !== routeName && this.routeNames.includes(routeName)) {
        this.$router.push({ name: routeName });
      }
    },

    getAllRouteNames(){
        this.$router.options.routes[0].children.forEach(element => {
            this.routeNames.push(element.name);
        });
    },

    showModal() {
      this.showUserInfo = true;
    },
  },
  mounted() {
    var user = this.$store.getters.getAuthUser;
    this.username = user.name;
    this.getAllRouteNames();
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

html { overflow-y: auto }
</style>