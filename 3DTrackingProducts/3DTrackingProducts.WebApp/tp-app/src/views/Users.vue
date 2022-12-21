<template>
  <v-data-table
    :headers="headers"
    :items="users"
    item-key="name"
    class="elevation-1"
    :search="search"
    :custom-filter="filterText"
  >
    <template v-slot:top>
      <v-text-field
        v-model="search"
        label="Search"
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
          this.users = response.data;
        })
        .catch((error) => {
          console.log(error);
        });
    },

    filterText (value, search) {
        return value != null &&
          search != null &&
          typeof value === 'string' &&
          value.toString().indexOf(search) !== -1
      },
  },

  computed:{
      headers () {
        return [
          {
            text: 'Id',
            align: 'start',
            sortable: false,
            value: 'id',
          },
          {
            text: 'First Name',
            align: 'start',
            sortable: false,
            value: 'firstName',
          },
          {
            text: 'Last Name',
            align: 'start',
            sortable: false,
            value: 'lastName',
          },
          {
            text: 'Email',
            align: 'start',
            sortable: false,
            value: 'email',
          },
        //   {
        //     text: 'Role',
        //     align: 'start',
        //     sortable: false,
        //     value: 'role',
        //   },
        ]
      },
  },
  mounted(){
      this.getUsers();
  }
};
</script>