<template>
  <v-data-table
    :headers="headers"
    :items="tags"
    item-key="name"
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
              New Tag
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
                      <!-- The EPC is the primary key and the physical tag's identity: it can be
                           typed when registering, but never rewritten on an existing tag. -->
                      <v-text-field
                        v-model="editedTag.EPC"
                        type="text"
                        label="EPC"
                        :disabled="isEditing"
                        :hint="isEditing ? 'The EPC identifies the physical tag and cannot be changed' : ''"
                        persistent-hint
                        required
                      ></v-text-field>
                    </v-col>

                    <v-col>
                      <v-combobox
                        v-model="categorySelected"
                        :items="categories"
                        item-value="id"
                        item-text="name"
                        :return-object="true"
                        label="Category"
                        clearable
                      ></v-combobox>
                    </v-col>
                  </v-row>

                  <v-row>
                    <v-col cols="12">
                      <v-text-field
                        v-model="editedTag.Description"
                        type="text"
                        label="Description"
                      ></v-text-field>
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
      <v-icon small class="mr-2" @click="editTag(item)"> mdi-pencil </v-icon>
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
      categories: [],
      editedIndex: -1,
      loadingTags: true,
      categorySelected: null,
      formError: "",
      // Kept separate from the editTag() method - assigning the tag being deleted onto `editTag`
      // used to overwrite the method itself, so the pencil icon threw after the first delete.
      tagToDelete: null,
      editedTag: {
        EPC: "",
        CategoryId: "",
        Description: "",
      },
      defaultTag: {
        EPC: "",
        CategoryId: "",
        Description: "",
      },
    };
  },

  methods: {
    getTags() {
      api.get("/tags/all", { timeout: 5000 })
        .then((response) => {
          console.log(response);
          this.tags = response.data;
        })
        .catch((error) => {
          console.log(error);
          this.loadingTags = false;
        });
    },

    getCategories() {
      api.get("/categories/all")
        .then((response) => {
          console.log(response.data);
          this.categories = response.data;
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

    createTag() {
      this.editedTag.CategoryId = this.categorySelected.id;
      api.post("/tags", this.editedTag)
        .then(() => {
          this.getTags();
          this.close();
        })
        .catch((error) => {
          console.log(error);
          this.formError = this.describe(error, "Could not create the tag.");
        });
    },

    updateTag() {
      const epc = this.editedTag.EPC;
      api.put("/tags/" + epc, {
          categoryId: this.categorySelected.id,
          description: this.editedTag.Description || null,
        })
        .then(() => {
          this.getTags();
          this.close();
        })
        .catch((error) => {
          console.log(error);
          this.formError = this.describe(error, "Could not update the tag.");
        });
    },

    deleteTag(tag) {
      this.tagToDelete = Object.assign({}, tag);
      this.dialogDelete = true;
    },

    deleteTagConfirm() {
      api.delete("/tags/" + this.tagToDelete.epc)
        .then(() => {
          this.getTags();
          this.closeDelete();
        })
        .catch((error) => {
          console.log(error);
        });
    },

    editTag(tag) {
      this.editedIndex = this.tags.indexOf(tag);
      this.formError = "";
      // The list rows are TagDtos (lowercase epc/category/description); the form works in the
      // shape the API expects back, so map across rather than spreading the row in as-is.
      this.editedTag = {
        EPC: tag.epc,
        CategoryId: "",
        Description: tag.description || "",
      };
      // TagDto carries the category *name*, so match it back to the list to preselect the combobox.
      this.categorySelected =
        this.categories.find((category) => category.name === tag.category) || null;
      this.dialog = true;
    },

    closeDelete() {
      this.dialogDelete = false;
      this.$nextTick(() => {
        this.tagToDelete = null;
      });
    },

    close() {
      this.dialog = false;
      this.$nextTick(() => {
        this.editedTag = Object.assign({}, this.defaultTag);
        this.categorySelected = null;
        this.formError = "";
        this.editedIndex = -1;
      });
    },

    describe(error, fallback) {
      const data = error && error.response && error.response.data;
      return typeof data === "string" && data ? data : fallback;
    },

    save() {
      if (!this.categorySelected || !this.categorySelected.id) {
        this.formError = "Pick a category before saving.";
        return;
      }

      if (this.editedIndex > -1) {
        this.updateTag();
      } else {
        this.createTag();
      }
    },
  },

  computed: {
    headers() {
      return [
        {
          text: "EPC",
          align: "start",
          sortable: false,
          value: "epc",
        },
        {
          text: "Category",
          align: "start",
          sortable: true,
          value: "category",
        },
        //Alterar o get da category para trazer a descrição da category e não o id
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
          value:"actions"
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
  watch: {
    tags() {
      if (this.tags.length > 0) {
        this.loadingTags = false;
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
    this.getTags();
    this.getCategories();
  },
};
</script>