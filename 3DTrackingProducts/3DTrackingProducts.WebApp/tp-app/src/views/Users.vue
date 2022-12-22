<template>
  <v-data-table
    :headers="headers"
    :items="users"
    item-key="name"
    class="elevation-1"
    :search="search"
    :custom-filter="filterText"
    light
    :loading="loadingUsers === true ? true : false"
  >
    <template v-slot:top>
      
      <v-toolbar flat>

          <v-toolbar-title>Users</v-toolbar-title>

          <v-divider
          class="mx-4"
          inset
          vertical
        ></v-divider>
        <v-spacer></v-spacer>
        <v-dialog
          v-model="dialog"
          max-width="500px"
        >
          <template v-slot:activator="{ on, attrs }">
            <v-btn
              color="primary"
              dark
              class="mb-2"
              v-bind="attrs"
              v-on="on"
            >
              New User
            </v-btn>
          </template>
        </v-dialog>

        <v-dialog v-model="dialogDelete" max-width="500px">
          <v-card>
            <v-card-title class="text-h5"
              >Are you sure you want to delete this item?</v-card-title
            >
            <v-card-actions>
              <v-spacer></v-spacer>
              <v-btn color="primary" text @click="closeDelete"
                >Cancel</v-btn
              >
              <v-btn color="primary" text @click="deleteUserConfirm"
                >OK</v-btn
              >
              <v-spacer></v-spacer>
            </v-card-actions>
          </v-card>
        </v-dialog>
      </v-toolbar>

      <v-text-field v-model="search" label="Search" class="mx-4"></v-text-field>
    </template>

    <template v-slot:[`item.actions`]="{ item }">
      <v-icon small class="mr-2" @click="editUser()"> mdi-pencil </v-icon>
      <v-icon small @click="deleteUser(item.email)"> mdi-delete </v-icon>
    </template>

  </v-data-table>
</template>
<script>
import axios from "axios";
export default {
  name: "MyUsers",

  data() {
    return {
      dialog: false,
      dialogDelete: false,
      search: "",
      users: [],
      loadingUsers: true,
      editedUser: {
        firstName: "",
        lastName: "",
        email: "",
        password: "",
      },
      defaultUser: {
        firstName: "",
        lastName: "",
        email: "",
        password: "",
      },
      selectedUserEmail:''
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

    filterText(value, search) {
      return (
        value != null &&
        search != null &&
        typeof value === "string" &&
        value.toString().indexOf(search) !== -1
      );
    },

    deleteUser(email){
        this.selectedUserEmail = email;
        this.dialogDelete = true;
    },

    deleteUserConfirm() {
        axios
        .delete("https://localhost:7168/api/users/" + this.selectedUserEmail)
        .then((response) => {
            console.log(response);
            this.getUsers();
            this.dialogDelete = false;
        })
        .catch((error) => {
            console.log(error);
        });
    },

    closeDelete() {
        this.dialogDelete = false;
    },

    editUser() {},
  },

  computed: {
    headers() {
      return [
        {
          text: "Id",
          align: "start",
          sortable: false,
          value: "id",
        },
        {
          text: "First Name",
          align: "start",
          sortable: true,
          value: "firstName",
        },
        {
          text: "Last Name",
          align: "start",
          sortable: false,
          value: "lastName",
        },
        {
          text: "Email",
          align: "start",
          sortable: false,
          value: "email",
        },
        {
          text: "Actions",
          value: "actions",
          sortable: false,
        },

        //   {
        //     text: 'Role',
        //     align: 'start',
        //     sortable: false,
        //     value: 'role',
        //   },
      ];
    },
  },
  watch: {
    users() {
      if (this.users.length > 0) {
        this.loadingUsers = false;
      }
    },
    // dialog(val) {
    //   val || this.close();
    // },
    // dialogDelete(val) {
    //   val || this.closeDelete();
    // },
  },
  mounted() {
    this.getUsers();
  },
};
</script>