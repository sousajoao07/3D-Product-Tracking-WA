<template>
    <v-container fluid>
        <v-row class="align-center mb-2">
            <v-col cols="12" md="8">
                <div class="text-h5">Rack Layout</div>
                <div class="text-subtitle-1 grey--text text--darken-1" v-if="rack.name">
                    {{ rack.name }}
                </div>
            </v-col>
            <v-col cols="12" md="4" class="text-md-right">
                <v-btn text color="primary" @click="goToList">
                    <v-icon left>mdi-format-list-bulleted</v-icon>
                    Manage as list
                </v-btn>
            </v-col>
        </v-row>

        <v-card v-if="rack.lines && rack.columns">
            <v-card-title class="text-h5 primary white--text">
                <v-icon left color="white">mdi-warehouse</v-icon>
                Warehouse Rack - {{ rack.name }} - Physical Layout
            </v-card-title>

            <v-card-text class="pa-6">
                <div class="rack-container">
                    <!-- Header -->
                    <div class="rack-header mb-4">
                        <v-chip color="info" small>{{ rack.columns }}x{{ rack.lines }} Matrix</v-chip>
                        <v-chip color="success" small class="ml-2">
                            {{ configuredCount }}/{{ totalCells }} Configured
                        </v-chip>
                    </div>

                    <!-- Rack Grid -->
                    <div class="rack-grid" :style="rackGridStyle">
                        <div v-for="cell in gridCells" :key="cell.label" class="rack-position"
                            :class="cell.position ? 'position-occupied' : 'position-empty'" @click="openCell(cell)">
                            <div class="position-label">{{ cell.label }}</div>
                            <div class="position-status">
                                <v-icon :color="cell.position ? 'white' : 'grey'" size="24">
                                    {{ cell.position ? 'mdi-tag-check' : 'mdi-tag-plus-outline' }}
                                </v-icon>
                            </div>
                            <div class="position-info">
                                <small>{{ cell.position ? (cell.position.epc || 'No control tag') : 'Empty' }}</small>
                            </div>
                        </div>
                    </div>

                    <!-- Legend -->
                    <div class="rack-legend mt-4">
                        <v-row>
                            <v-col cols="6">
                                <div class="legend-item">
                                    <div class="legend-color occupied"></div>
                                    <span class="ml-2">Configured</span>
                                </div>
                            </v-col>
                            <v-col cols="6">
                                <div class="legend-item">
                                    <div class="legend-color empty"></div>
                                    <span class="ml-2">Empty</span>
                                </div>
                            </v-col>
                        </v-row>
                    </div>
                </div>
            </v-card-text>
        </v-card>

        <v-alert v-else type="info" text>Loading rack…</v-alert>

        <!-- Add / edit a position, opened by clicking a grid cell -->
        <v-dialog v-model="dialog" @input="onDialogChange" max-width="500px">
            <v-form ref="form" v-model="valid" @submit.prevent="save" lazy-validation>
                <v-card>
                    <v-card-title>
                        <span class="text-h5">{{ formTitle }}</span>
                    </v-card-title>
                    <v-card-text>
                        <v-text-field v-model="position.line" type="number" label="Line"></v-text-field>

                        <v-text-field v-model="position.column" type="number" label="Column"></v-text-field>

                        <v-text-field v-model="position.distance" type="number" step="0.1" label="Distance"></v-text-field>

                        <v-combobox v-model="tagSelected" v-if="editedIndex === -1" :items="tags" item-value="id"
                            item-text="epc" :return-object="true" label="Control Tags" clearable></v-combobox>
                        <v-card-actions>
                            <v-btn v-if="editedIndex !== -1" color="error" text @click="confirmDelete"> Delete </v-btn>
                            <v-spacer></v-spacer>
                            <v-btn color="primary" text @click="closeDialog"> Cancel </v-btn>
                            <v-btn color="primary" text type="submit"> Save </v-btn>
                        </v-card-actions>
                    </v-card-text>
                </v-card>
            </v-form>
        </v-dialog>

        <!-- Confirm before freeing up a slot - it unbinds the control tag from this line/column. -->
        <v-dialog v-model="dialogDelete" max-width="400px">
            <v-card>
                <v-card-title class="text-h6">Delete this position?</v-card-title>
                <v-card-text v-if="positionToDelete && positionToDelete.epc">
                    This frees the slot from control tag <strong>{{ positionToDelete.epc }}</strong>.
                </v-card-text>
                <v-card-actions>
                    <v-spacer></v-spacer>
                    <v-btn text @click="dialogDelete = false; positionToDelete = null">Cancel</v-btn>
                    <v-btn color="error" text @click="deletePosition">Delete</v-btn>
                </v-card-actions>
            </v-card>
        </v-dialog>

        <v-snackbar v-model="snackbar" top right color="error" timeout="5000" elevation="6">
            {{ errorMessage }}
            <template v-slot:action="{ attrs }">
                <v-btn text v-bind="attrs" @click="snackbar = false"><v-icon>mdi-close</v-icon></v-btn>
            </template>
        </v-snackbar>
    </v-container>
</template>

<script>
import { defineComponent } from 'vue'
import api from "../services/api"

const ALPHABET = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ'

export default defineComponent({
    name: 'RackLayoutView',
    data() {
        return {
            rackId: "",
            rack: { name: "", lines: 0, columns: 0 },
            positions: [],
            tags: [],
            dialog: false,
            dialogDelete: false,
            positionToDelete: null,
            valid: true,
            editedIndex: -1,
            tagSelected: null,
            position: { line: "", column: "", rackId: "", epc: "", distance: "" },
            snackbar: false,
            errorMessage: "",
        }
    },

    computed: {
        formTitle() {
            return this.editedIndex === -1 ? "New Position" : "Edit Position";
        },
        configuredCount() {
            return this.positions.length;
        },
        totalCells() {
            return (this.rack.lines || 0) * (this.rack.columns || 0);
        },
        rackGridStyle() {
            return {
                gridTemplateColumns: `repeat(${this.rack.columns}, 1fr)`,
                gridTemplateRows: `repeat(${this.rack.lines}, 1fr)`
            };
        },
        gridCells() {
            const cells = [];
            for (let r = 1; r <= this.rack.lines; r++) {
                for (let c = 1; c <= this.rack.columns; c++) {
                    const position = this.positions.find(
                        p => Number(p.line) === r && Number(p.column) === c
                    ) || null;
                    cells.push({
                        line: r,
                        column: c,
                        label: `${ALPHABET[r - 1] || '?'}${c}`,
                        position
                    });
                }
            }
            return cells;
        }
    },

    methods: {
        freshPosition() {
            return { line: "", column: "", rackId: "", epc: "", distance: "" };
        },

        loadRack() {
            api.get(`/racks/${this.rackId}`, { timeout: 5000 })
                .then((response) => { this.rack = response.data; })
                .catch((error) => {
                    console.error(error);
                    this.showError("Error loading rack");
                });
        },

        loadPositions() {
            api.get(`/rackPositions/${this.rackId}`, { timeout: 5000 })
                .then((response) => { this.positions = response.data; })
                .catch((error) => { console.error(error); });
        },

        getControlTags() {
            api.get("/controlTag/available", { timeout: 5000 })
                .then((response) => { this.tags = response.data; })
                .catch((error) => { console.error(error); });
        },

        // "available" means "not bound to any position yet", so the list goes stale the moment a
        // position is created or deleted. Loading it only on mount meant a control tag freed by a
        // delete never came back in the dropdown, and one just used was still offered (and then
        // rejected as already assigned) until the page was reloaded.
        refresh() {
            this.loadPositions();
            this.getControlTags();
        },

        describe(error, fallback) {
            const data = error && error.response && error.response.data;
            return typeof data === "string" && data ? data : fallback;
        },

        openCell(cell) {
            if (cell.position) {
                this.editPosition(cell.position);
            } else {
                this.openNewPosition(cell);
            }
        },

        openNewPosition(cell) {
            this.editedIndex = -1;
            this.tagSelected = null;
            this.position = this.freshPosition();
            if (cell) {
                this.position.line = cell.line;
                this.position.column = cell.column;
            }
            this.dialog = true;
        },

        editPosition(position) {
            this.editedIndex = this.positions.indexOf(position);
            this.position = structuredClone(position);
            this.dialog = true;
        },

        save() {
            this.editedIndex === -1 ? this.addPosition() : this.updatePosition();
        },

        addPosition() {
            if (!this.tagSelected?.epc) {
                this.showError("Pick a control tag for this position.");
                return;
            }

            this.position.rackId = this.rackId;
            this.position.epc = this.tagSelected.epc;
            api.post("/rackPositions", this.position)
                .then(() => {
                    this.refresh();
                    this.closeDialog();
                })
                .catch((error) => {
                    console.error(error);
                    this.showError(this.describe(error, "Error creating position"));
                });
        },

        updatePosition() {
            const positionId = this.position.id;
            const updatedPosition = {
                line: this.position.line,
                column: this.position.column,
                distance: this.position.distance
            };
            api.put(`/rackPositions/${positionId}`, updatedPosition)
                .then(() => {
                    this.refresh();
                    this.closeDialog();
                })
                .catch((error) => {
                    console.error(error);
                    this.showError(this.describe(error, "Error updating position"));
                });
        },

        closeDialog() {
            this.dialog = false;
            this.tagSelected = null;
            this.$nextTick(() => {
                this.position = this.freshPosition();
                this.editedIndex = -1;
            });
        },

        confirmDelete() {
            // Closing `dialog` here fires onDialogChange -> closeDialog, which resets `position` -
            // keep our own copy of what's being deleted so that reset can't race the confirmation.
            this.positionToDelete = { id: this.position.id, epc: this.position.epc };
            this.dialog = false;
            this.dialogDelete = true;
        },

        deletePosition() {
            const positionId = this.positionToDelete?.id;
            api.delete(`/rackPositions/${positionId}`)
                .then(() => {
                    this.dialogDelete = false;
                    this.positionToDelete = null;
                    // Refreshes the control tags too: deleting a position frees its tag, and it has
                    // to be offered again straight away for the slot to be re-created.
                    this.refresh();
                })
                .catch((error) => {
                    console.error(error);
                    this.dialogDelete = false;
                    this.showError(this.describe(error, "Error deleting position"));
                });
        },

        onDialogChange(isVisible) {
            if (!isVisible) {
                this.closeDialog();
            }
        },

        showError(msg) {
            this.errorMessage = msg;
            this.snackbar = false;
            this.$nextTick(() => { this.snackbar = true; });
        },

        goToList() {
            this.$router.push(`/Racks/${this.rackId}/Positions`);
        }
    },

    mounted() {
        this.rackId = this.$route.params.rackId;
        this.loadRack();
        this.loadPositions();
        this.getControlTags();
    },
})
</script>

<style scoped>
.rack-container {
    max-width: 600px;
    margin: 0 auto;
}

.rack-header {
    text-align: center;
}

.rack-grid {
    display: grid;
    gap: 16px;
    margin: 24px 0;
}

.rack-position {
    border: 2px solid #e0e0e0;
    border-radius: 8px;
    padding: 16px;
    text-align: center;
    cursor: pointer;
    transition: all 0.3s ease;
    min-height: 120px;
    display: flex;
    flex-direction: column;
    justify-content: space-between;
}

.rack-position:hover {
    transform: translateY(-2px);
    box-shadow: 0 4px 12px rgba(0, 0, 0, 0.15);
}

.position-occupied {
    background: linear-gradient(135deg, #4caf50, #45a049);
    border-color: #4caf50;
    color: white;
}

.position-empty {
    background: linear-gradient(135deg, #f5f5f5, #eeeeee);
    border-color: #bdbdbd;
    color: #666;
}

.position-label {
    font-weight: bold;
    font-size: 18px;
    margin-bottom: 8px;
}

.position-status {
    margin: 8px 0;
}

.position-info {
    font-size: 12px;
    opacity: 0.9;
}

.rack-legend {
    border-top: 1px solid #e0e0e0;
    padding-top: 16px;
}

.legend-item {
    display: flex;
    align-items: center;
}

.legend-color {
    width: 20px;
    height: 20px;
    border-radius: 4px;
    border: 1px solid #ccc;
}

.legend-color.occupied {
    background: #4caf50;
}

.legend-color.empty {
    background: #f5f5f5;
}
</style>
