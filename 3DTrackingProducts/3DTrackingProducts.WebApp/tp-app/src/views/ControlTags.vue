<template>
  <v-data-table
    :headers="headers"
    :items="tags"
    item-key="epc"
    class="elevation-1"
    :search="search"
    :custom-filter="filterText"
    light
    :loading="loadingTags === true ? true : false"
  >
    <template v-slot:top>
      <v-toolbar flat>
        <v-toolbar-title>{{ $route.name }}</v-toolbar-title>

        <v-divider class="mx-4" inset vertical></v-divider>
        <v-spacer></v-spacer>
        <v-dialog v-model="dialog" max-width="500px">
          <template v-slot:activator="{ on, attrs }">
            <v-btn color="primary" dark class="mb-2" v-bind="attrs" v-on="on">
              New Control Tag
            </v-btn>
          </template>
          <form ref="form" @submit.prevent="save">
            <v-card>
              <v-card-title>
                <span class="text-h5">{{ formTitle }}</span>
              </v-card-title>

              <v-card-text>
                <v-container>
                  <v-row>
                    <v-col cols="12" sm="6" md="4">
                      <!-- The EPC is the primary key and what a rack position binds to: it can be
                           typed when registering the tag, but never rewritten afterwards. -->
                      <v-text-field
                        v-model="editedTag.epc"
                        type="text"
                        label="EPC"
                        :disabled="isEditing"
                        :hint="isEditing ? 'The EPC identifies the physical tag and cannot be changed' : ''"
                        persistent-hint
                        required
                      ></v-text-field>
                    </v-col>
                    <v-col cols="12" sm="6" md="4">
                      <v-text-field
                        v-model="editedTag.description"
                        type="text"
                        label="Description"
                        required
                      ></v-text-field>
                    </v-col>
                    <v-col cols="12" sm="6" md="6">
                   <v-combobox
                        v-model="roomSelected"
                        :items="rooms"
                        item-value="id"
                        item-text="name"
                        :return-object="true"
                        label="Room"
                        clearable
                      ></v-combobox>
                    </v-col>
                  </v-row>

                  <v-alert v-if="formError" type="error" dense text class="mb-0">
                    {{ formError }}
                  </v-alert>
                </v-container>
              </v-card-text>

              <v-card-actions>
                <v-spacer></v-spacer>
                <v-btn color="primary" text @click="close"> Cancel </v-btn>
                <v-btn color="primary" text type="submit"> Save </v-btn>
              </v-card-actions>
            </v-card>
          </form>
        </v-dialog>

        <v-dialog v-model="dialogDelete" max-width="500px">
          <v-card>
            <v-card-title class="text-h5">{{ warningMessage }}</v-card-title>
            <v-card-actions>
              <v-spacer></v-spacer>
              <v-btn color="primary" text @click="closeDelete">Cancel</v-btn>
              <v-btn color="primary" text @click="deleteTagConfirm">OK</v-btn>
              <v-spacer></v-spacer>
            </v-card-actions>
          </v-card>
        </v-dialog>
      </v-toolbar>

      <v-text-field v-model="search" label="Search" class="mx-4"></v-text-field>
    </template>

    <template v-slot:[`item.actions`]="{ item }">
      <v-icon small class="mr-2" @click="openDialogEditTag(item)">
        mdi-pencil
      </v-icon>
      <v-icon small @click="deleteTag(item)"> mdi-delete </v-icon>
    </template>
  </v-data-table>
</template>
<script>
import api from "../services/api";
export default {
  name: "MyTag",

  data() {
    return {
      warningMessage: "Are you sure you want to delete this item?",
      dialog: false,
      dialogDelete: false,
      search: "",
      tags: [],
      rooms: [],
      roomSelected: null,
      editedIndex: -1,
      loadingTags: true,
      tagSelected: null,
      formError: "",
      // The EPC the row was opened with. The form's EPC field is bound to editedTag.epc, so using
      // that in the PUT url meant any typo there addressed a tag that does not exist (a silent 404).
      originalEpc: "",
      tagToDelete: null,
      editedTag: {
        description: "",
        roomId: "",
        epc: "",
      },
      defaultTag: {
        description: "",
        roomId: "",
        epc: "",
      },
    };
  },

  methods: {
    getRooms() {
      api.get("/rooms/all", { timeout: 5000 })
        .then((response) => {
          console.log(response.data);
          this.rooms = response.data;
        })
        .catch((error) => {
          console.log(error);
          this.loadingTags = false;
        });
    },

    getControlTags() {
      api.get("/controlTag/all", { timeout: 5000 })
        .then((response) => {
          console.log(response.data);
          this.tags = response.data;
          this.loadingTags = false;
        })
        .catch((error) => {
          console.log(error);
          this.loadingTags = false;
        });
    },

    createTag() {
      api.post("/controlTag", {
          epc: this.editedTag.epc,
          description: this.editedTag.description,
          roomId: this.roomSelected.id,
        })
        .then(() => {
          this.getControlTags();
          this.close();
        })
        .catch((error) => {
          console.log(error);
          this.formError = this.describe(error, "Could not create the control tag.");
        });
    },

    editTag() {
      // The room comes from the combobox, not from the row the dialog was opened with - reading
      // editedTag.roomId sent back the value already stored, so changing the room did nothing.
      api.put(`/controlTag/${this.originalEpc}`, {
          epc: this.originalEpc,
          description: this.editedTag.description,
          roomId: this.roomSelected.id,
        })
        .then(() => {
          this.getControlTags();
          this.close();
        })
        .catch((error) => {
          console.log(error);
          this.formError = this.describe(error, "Could not update the control tag.");
        });
    },

    deleteTag(tag) {
      this.tagToDelete = Object.assign({}, tag);
      this.dialogDelete = true;
    },

    deleteTagConfirm() {
      api.delete(`/controlTag/${this.tagToDelete.epc}`)
        .then((response) => {
          console.log(response);
          this.getControlTags();
          this.closeDelete();
        })
        .catch((error) => {
          console.log(error);
        });
    },

    openDialogEditTag(tag) {
      this.editedIndex = this.tags.indexOf(tag);
      this.formError = "";
      this.editedTag = Object.assign({}, tag);
      this.originalEpc = tag.epc;
      this.roomSelected = this.getObjectById(this.rooms, tag.roomId) || null;
      this.dialog = true;
    },

    closeDelete() {
      this.dialogDelete = false;
      this.$nextTick(() => {
        this.tagToDelete = null;
      });
    },

    close() {
      this.roomSelected = null;
      this.dialog = false;
      this.$nextTick(() => {
        this.editedTag = Object.assign({}, this.defaultTag);
        this.originalEpc = "";
        this.formError = "";
        this.editedIndex = -1;
      });
    },

    describe(error, fallback) {
      const data = error && error.response && error.response.data;
      return typeof data === "string" && data ? data : fallback;
    },

    filterText(value, search) {
      return (
        value != null &&
        search != null &&
        typeof value === "string" &&
        value.toString().indexOf(search) !== -1
      );
    },

    save() {
      this.formError = "";

      if (!this.editedTag.epc) {
        this.formError = "An EPC is required.";
        return;
      }

      if (!this.editedTag.description) {
        this.formError = "A description is required.";
        return;
      }

      // The room is mandatory on the entity, so a cleared combobox has to be caught here - the
      // dialog used to close regardless and the failure was only visible in the console.
      if (!this.roomSelected || !this.roomSelected.id) {
        this.formError = "Pick a room before saving.";
        return;
      }

      if (this.editedIndex > -1) {
        this.editTag();
      } else {
        this.createTag();
      }
    },

    getObjectById(array, id) {
      return array.find(obj => obj.id === id);
    }
  },

  

  computed: {
    headers() {
      return [
        // {
        //   text: "Id",
        //   align: "start",
        //   sortable: false,
        //   value: "id",
        //   visible: false,
        // },
        {
          text: "EPC",
          align: "start",
          sortable: false,
          value: "epc",
        },
        {
          text: "Room",
          align: "start",
          sortable: false,
          value: "room",
        },
        {
          text: "Description",
          align: "start",
          sortable: false,
          value: "description",
        },
        {
          text: "Actions",
          align: "end",
          sortable: false,
          value: "actions",
        },
      ];
    },

    formTitle() {
      return this.editedIndex === -1 ? "New Tag" : "Edit Tag";
    },

    isEditing() {
      return this.editedIndex > -1;
    },
  },
  mounted() {
    this.getControlTags();
    this.getRooms();
  },
};
</script>