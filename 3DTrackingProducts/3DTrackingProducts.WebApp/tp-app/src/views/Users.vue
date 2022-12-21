<template>
  <v-data-table
    :headers="headers"
    :items="users"
    item-key="name"
    class="elevation-1"
    :search="search"
    :custom-filter="filterOnlyCapsText"
  >
    <template v-slot:top>
      <v-text-field
        v-model="search"
        label="Search (UPPER CASE ONLY)"
        class="mx-4"
      ></v-text-field>
    </template>
  </v-data-table>
</template>
<script>
import axios from "axios";
export default {
  name: "MyUsers",

  data() {
    return {
      search: "",
      users: [],
    };
  },

  methods: {
    getUsers() {
      axios
        .get("https://localhost:7168/api/users/all")
        .then((response) => {
          console.log(response);
        })
        .catch((error) => {
          console.log(error);
        });
    },

    filterOnlyCapsText (value, search, item) {
        console.log(item)
        return value != null &&
          search != null &&
          typeof value === 'string' &&
          value.toString().toLocaleUpperCase().indexOf(search) !== -1
      },
  },

  computed:{

  }
};
</script>