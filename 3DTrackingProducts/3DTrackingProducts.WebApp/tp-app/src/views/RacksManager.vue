<template>
    <v-data-table :headers="headers" :items="racks" item-key="id" class="elevation-1" :search="search"
        :custom-filter="filterText" light :loading="loadingRacks === true ? true : false">
        <template v-slot:top>
            <v-toolbar flat>
                <v-toolbar-title>{{ $route.name }}</v-toolbar-title>
                <v-divider class="mx-4" inset vertical></v-divider>
                <v-spacer></v-spacer>
                <v-dialog v-model="dialog" @input="onDialogChange" max-width="500px">
                    <template v-slot:activator="{ on, attrs }">
                        <v-btn color="primary" dark class="mb-2" v-bind="attrs" v-on="on">
                            New Rack
                        </v-btn>
                    </template>
                    <v-form ref="form" v-model="valid" @submit.prevent="save" lazy-validation>
                        <v-card>
                            <v-card-title>
                                <span class="text-h5">{{ formTitle }}</span>
                            </v-card-title>
                            <v-card-text>
                                <v-text-field v-model="rack.name" type="" label="Rack name"></v-text-field>

                                <v-text-field v-model="rack.columns" type="number" label="Number of columns" step="1"
                                    :rules="[integerRule]"></v-text-field>

                                <v-text-field v-model="rack.lines" type="number" label="Number of lines" step="1"
                                    :rules="[integerRule]"></v-text-field>
                                <v-combobox v-model="roomSelected" v-if="editedIndex === -1" :items="rooms"
                                    item-value="id" item-text="name" :return-object="true" label="Room"
                                    clearable></v-combobox>

                                <!-- Where the rack stands on the room floor. This is what tells an
                                     operator where to walk to find a product. -->
                                <v-row>
                                    <v-col cols="6">
                                        <v-text-field v-model="rack.positionX" type="number" step="0.1"
                                            label="Position X (m)" :suffix="roomBounds.x"
                                            :rules="[withinRoomX]"></v-text-field>
                                    </v-col>
                                    <v-col cols="6">
                                        <v-text-field v-model="rack.positionY" type="number" step="0.1"
                                            label="Position Y (m)" :suffix="roomBounds.y"
                                            :rules="[withinRoomY]"></v-text-field>
                                    </v-col>
                                </v-row>
                            </v-card-text>
                            <v-card-actions>
                                <v-spacer></v-spacer>
                                <v-btn color="primary" text @click="closeDialog"> Cancel </v-btn>
                                <v-btn color="primary" text type="submit"> Save </v-btn>
                            </v-card-actions>
                        </v-card>
                    </v-form>
                </v-dialog>
            </v-toolbar>
            <v-text-field v-model="search" label="Search" class="mx-4"></v-text-field>
        </template>
        <template v-slot:[`item.position`]="{ item }">
            {{ item.positionX }}, {{ item.positionY }} m
        </template>
        <template v-slot:[`item.actions`]="{ item }">
            <v-tooltip bottom color="secondary">
                <template v-slot:activator="{ on, attrs }">
                    <v-icon @click="editRack(item)" class="mr-2" color="secondary" small v-bind="attrs" v-on="on">
                        mdi-pencil
                    </v-icon>
                </template>
                <span>Edit</span>
            </v-tooltip>
            <v-tooltip bottom color="error">
                <template v-slot:activator="{ on, attrs }">
                    <v-icon @click="deleteRack(item)" class="mr-2" color="error" small v-bind="attrs" v-on="on">
                        mdi-delete
                    </v-icon>
                </template>
                <span>Delete</span>
            </v-tooltip>
            <v-tooltip bottom color="primary">
                <template v-slot:activator="{ on, attrs }">
                    <v-icon @click="positions(item.id)" class="mr-2" color="primary" small v-bind="attrs" v-on="on">
                        mdi-view-grid-plus
                    </v-icon>
                </template>
                <span>Manage Positions</span>
            </v-tooltip>
            <v-tooltip bottom color="info">
                <template v-slot:activator="{ on, attrs }">
                    <v-icon @click="viewRackLayout(item.id)" class="mr-2" color="info" small v-bind="attrs" v-on="on">
                        mdi-view-grid-outline
                    </v-icon>
                </template>
                <span>View layout</span>
            </v-tooltip>
        </template>
    </v-data-table>
</template>

<script>

//import api from "../services/api";
import api from "../services/api";

export default {
    name: "RacksManagerView",
    data() {
        return {
            search: "",
            valid: true,
            dialog: false,
            loadingRacks: true,
            editedIndex: -1,
            roomSelected: null,
            rooms: [],
            racks: [],
            editedRack: {},
            defaultRack: {
                name: "",
                lines: "",
                columns: "",
                room: "",
                positionX: 0,
                positionY: 0
            },
            rack: {
                name: "",
                lines: "",
                columns: "",
                room: "",
                positionX: 0,
                positionY: 0
            },
            integerRule: (value) => {
                if (value === '' || value === null) return false;
                return Number.isInteger(+value) || 'Apenas números inteiros';
            }
        }
    },

    methods: {
        getRooms() {
            api.get("/rooms/all", { timeout: 5000 })
                .then((response) => { this.rooms = response.data; })
                .catch((error) => {
                    console.log(error);
                    this.loadingTags = false;
                });
        },

        getRacks() {
            api.get("/racks", { timeout: 5000 })
                .then((response) => {
                    const data = response.data && Array.isArray(response.data) ? response.data : [];
                    this.racks = data;
                    this.loadingRacks = false;
                })
                .catch((error) => {
                    console.error(error);
                    this.loadingRacks = false;
                });
        },

        addRack() {
            this.rack.roomId = this.roomSelected.id;
            api.post("/racks", this.rack)
                .then((response) => {
                    if (response.status === 201) {
                        this.dialog = false;
                        this.getRacks();
                    }
                })
                .catch((error) => {
                    console.error(error);
                });
        },

        updateRack() {
            const updates = {}

            // Collect changed fields
            for (const key in this.rack) {
                if (this.rack[key] !== this.editedRack[key]) {
                    updates[key] = this.rack[key];
                }
            }

            const changedCount = Object.keys(updates).length;
            if (changedCount === 0) {
                this.dialog = false;
                return;
            }

            api.patch(`/racks/${this.rack.id}`, updates)
                .then(() => {
                    this.dialog = false;
                    this.getRacks()
                }
                )
                .catch((error) => console.error(error));

        },

        deleteRack(rack) {
            api.delete("/racks/" + rack.id)
                .then((response) => {
                    console.log(response);
                    this.getRacks();
                    this.$nextTick(() => {
                        this.rack = structuredClone(this.defaultRack);
                        this.editedIndex = -1;
                    });
                })
                .catch((error) => {
                    console.log(error);
                });

        },

        save() {
            this.editedIndex === -1 ? this.addRack() : this.updateRack();
        },

        closeDialog() {
            this.dialog = false;
            this.roomSelected = null;
            this.$nextTick(() => {
                this.rack = structuredClone(this.defaultRack);
                this.editedIndex = -1;
            });
        },

        editRack(rack) {
            this.editedIndex = this.racks.indexOf(rack)
            this.rack = structuredClone(rack);
            this.editedRack = structuredClone(rack);
            this.dialog = true;
        },

        withinRoomX(value) {
            return this.withinRoom(value, this.selectedRoom && this.selectedRoom.width, "width");
        },

        withinRoomY(value) {
            return this.withinRoom(value, this.selectedRoom && this.selectedRoom.length, "length");
        },

        withinRoom(value, max, dimension) {
            const number = Number(value);

            if (value === "" || value === null || Number.isNaN(number)) return "Required";
            if (number < 0) return "Cannot be negative";
            if (max != null && number > max) return `Outside the room ${dimension} (${max} m)`;

            return true;
        },

        filterText(value, search) {
            return (
                value != null &&
                search != null &&
                typeof value === "string" &&
                value.toString().indexOf(search) !== -1
            );
        },


        onDialogChange(isVisible) {
            if (!isVisible) { 
                this.closeDialog();
            }
        },

        positions(rackId) {
            this.$router.push({ name: 'Rack Positions', params: { rackId } });
        },

        viewRackLayout(rackId) {
            this.$router.push({ name: 'Rack Layout', params: { rackId } });
        }

    },
    computed: {
        // The room a rack belongs to bounds its position: on create the room comes from the
        // picker, on edit from the rack itself.
        selectedRoom() {
            if (this.editedIndex === -1) {
                return this.roomSelected || null;
            }
            return this.rooms.find((room) => room.id === this.rack.roomId) || null;
        },

        roomBounds() {
            const room = this.selectedRoom;
            return room
                ? { x: `/ ${room.width} m`, y: `/ ${room.length} m` }
                : { x: "m", y: "m" };
        },

        headers() {
            return [
                {
                    text: "Id",
                    align: "start",
                    sortable: true,
                    value: "id",
                    hidden: true,
                },
                {
                    text: "Room",
                    align: "start",
                    sortable: false,
                    value: "room",
                },
                {
                    text: "Name",
                    align: "start",
                    sortable: true,
                    value: "name",
                },
                {
                    text: "Columns",
                    align: "start",
                    sortable: true,
                    value: "columns",
                },
                {
                    text: "Lines",
                    align: "start",
                    sortable: true,
                    value: "lines",
                },
                {
                    text: "Position (x, y)",
                    align: "start",
                    sortable: false,
                    value: "position",
                },
                {
                    text: "Actions",
                    align: "end",
                    sortable: false,
                    value: "actions"
                },
            ]
        },
        formTitle() {
            return this.editedIndex === -1 ? "New Rack" : "Edit Rack";
        }
    },
    watch: {
        racks() {
            if (this.racks.length > 0) this.loadingRacks = false;
        }
    },
    mounted() {
        this.getRacks();
        this.getRooms();
    }
}
</script>
