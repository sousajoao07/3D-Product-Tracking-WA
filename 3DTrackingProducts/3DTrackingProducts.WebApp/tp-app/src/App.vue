<template>
  <v-app>
     <v-navigation-drawer
      v-model="drawer"
      app
      v-if="isAuthenticated"
    >
    <v-list-item>
        <v-list-item-content>
          <v-list-item-title class="text-h6">
            {{ title }}
          </v-list-item-title>
          <v-list-item-subtitle>
            {{ subtitle }}
          </v-list-item-subtitle>
        </v-list-item-content>
      </v-list-item>

      <v-divider></v-divider>
     <v-list>
       
        <v-list-item
          v-for="m in modules"
          :key="m"
          link
        >
          <v-list-item-content>
            <v-list-item-title> {{ m }}</v-list-item-title>
          </v-list-item-content>
        </v-list-item>
      </v-list>
    </v-navigation-drawer>

    <v-app-bar app 
    color = "deep-purple darken-4"
    v-if="isAuthenticated"
    >
      <v-app-bar-nav-icon @click="drawer = !drawer"></v-app-bar-nav-icon>

      <v-toolbar-title>{{ title }}</v-toolbar-title>
    </v-app-bar>

    <v-main>
      <router-view></router-view>
    </v-main>
  </v-app>
</template>

<script>

export default {
  name: 'App',

  components: {
  },

  data: () => ({
    drawer: null,
    showNavbar: false,
    title: '3D Tracking App',
    subtitle: 'Produto IPLeiria',
    modules:[
      'Users',
      'Tags',
    ]
  }),

  computed:{
        isAuthenticated() {
                console.log(this.$store.getters.isAuthenticated);
                return this.$store.getters.isAuthenticated;
            }
  },

};
</script>