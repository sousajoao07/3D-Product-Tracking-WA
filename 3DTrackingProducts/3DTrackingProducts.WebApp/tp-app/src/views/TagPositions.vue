<template>
    <v-container fluid>
        <v-row>
            <v-col cols="20" md="4">
                <form ref="form" @submit.prevent="getPosition()">
                    <!-- EPCs differ only in their last few characters, so the description is
                         what actually tells two products apart in this list. -->
                    <v-combobox v-model="tagSelected" :items="tagOptions" item-value="epc" item-text="label"
                        :return-object="true" label="Tag" clearable></v-combobox>
                    <v-btn type="submit" class="mt-4" color="primary">Submit</v-btn>
                </form>
            </v-col>
            <v-col>
                <highcharts :options="chartOptions"></highcharts>
            </v-col>
        </v-row>

        <v-row>
            <v-col cols="12">
                <v-card v-if="showRackLayout">
                    <v-card-title class="text-h5 primary white--text">
                        <v-icon left color="white">mdi-warehouse</v-icon>
                        Warehouse Rack - {{ rackName }} - Physical Layout
                    </v-card-title>

                    <v-card-text class="pa-6">
                        <div class="rack-container">
                            <!-- Header -->
                            <div class="rack-header mb-4">
                                <v-chip color="info" small>{{ columns }}x{{ lines }} Matrix</v-chip>
                                <v-chip color="success" small class="ml-2">
                                    {{ occupiedPositions }}/{{ rackPositions.length }} Occupied
                                </v-chip>
                                <v-chip v-if="shownTagLabel" color="primary" small class="ml-2">
                                    <v-icon left x-small>mdi-tag</v-icon>{{ shownTagLabel }}
                                </v-chip>
                            </div>

                            <!-- Rack Grid -->
                            <div class="rack-grid" :style="rackGridStyle">
                                <div v-for="(position, index) in rackPositions" :key="index" class="rack-position"
                                    :class="getPositionClass(position)">
                                    <div class="position-label">{{ position.label }}</div>
                                    <div class="position-status">
                                        <v-icon :color="position.occupied ? 'white' : 'grey'" size="24">
                                            {{ position.occupied ? 'mdi-package-variant' : 'mdi-package-variant-closed'
                                            }}
                                        </v-icon>
                                    </div>
                                    <div class="position-info">
                                        <small>{{ position.occupied ? position.item : 'Empty' }}</small>
                                    </div>
                                </div>
                            </div>

                            <!-- Legend -->
                            <div class="rack-legend mt-4">
                                <v-row>
                                    <v-col cols="6">
                                        <div class="legend-item">
                                            <div class="legend-color occupied"></div>
                                            <span class="ml-2">Occupied</span>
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

                            <!-- Action Buttons -->
                            <!-- <div class="rack-actions mt-4">
                <v-btn color="primary" @click="optimizeLayout" class="mr-2">
                  <v-icon left>mdi-auto-fix</v-icon>
                  Optimize Layout
                </v-btn>
                <v-btn color="secondary" @click="clearAll" class="mr-2">
                  <v-icon left>mdi-delete-sweep</v-icon>
                  Clear All
                </v-btn>
                <v-btn color="success" @click="generateReport">
                  <v-icon left>mdi-file-chart</v-icon>
                  Generate Report
                </v-btn>
              </div> -->
                        </div>
                    </v-card-text>
                </v-card>
            </v-col>
        </v-row>

        <!-- Registrations are appended, never replaced, so this is every place the tag has ever been
             recorded - clicking an entry redraws the grid/plan above for that point in time. -->
        <v-row v-if="history.length">
            <v-col cols="12">
                <v-card>
                    <v-card-title>
                        <v-icon left>mdi-history</v-icon>
                        Position history
                    </v-card-title>
                    <v-card-text>
                        <v-list dense>
                            <v-list-item-group v-model="selectedHistoryIndex" color="primary">
                                <v-list-item v-for="(entry, index) in history" :key="entry.id"
                                    @click="showHistoryEntry(index)">
                                    <v-list-item-content>
                                        <v-list-item-title>
                                            {{ entry.rackName }} · Line {{ entry.line }} · Column {{ entry.column }}
                                            <v-chip v-if="index === 0" x-small color="primary" class="ml-1">current</v-chip>
                                        </v-list-item-title>
                                        <v-list-item-subtitle>
                                            {{ formatDate(entry.created) }} · {{ entry.distance }} m from the control tag
                                        </v-list-item-subtitle>
                                    </v-list-item-content>
                                    <v-list-item-action>
                                        <v-btn icon color="error" @click.stop="confirmDeleteEntry(entry)">
                                            <v-icon small>mdi-delete</v-icon>
                                        </v-btn>
                                    </v-list-item-action>
                                </v-list-item>
                            </v-list-item-group>
                        </v-list>
                    </v-card-text>
                </v-card>
            </v-col>
        </v-row>

        <v-dialog v-model="dialogDeleteEntry" max-width="420px">
            <v-card>
                <v-card-title class="text-h6">Delete this history entry?</v-card-title>
                <v-card-text v-if="entryToDelete">
                    Removes the record of this product at
                    <strong>{{ entryToDelete.rackName }} · Line {{ entryToDelete.line }} · Column {{ entryToDelete.column }}</strong>
                    on {{ formatDate(entryToDelete.created) }}. The rest of its history is kept.
                </v-card-text>
                <v-card-actions>
                    <v-spacer></v-spacer>
                    <v-btn text @click="dialogDeleteEntry = false; entryToDelete = null">Cancel</v-btn>
                    <v-btn color="error" text @click="deleteEntry">Delete</v-btn>
                </v-card-actions>
            </v-card>
        </v-dialog>
    </v-container>
</template>

<script>
import api from "../services/api";
export default {
    name: "TagPositionsView",
    data() {
        return {
            showRackLayout: false,
            rackName: "",
            tags: [],
            tagSelected: null,
            // The tag the layout below belongs to. Kept apart from tagSelected so changing the
            // dropdown does not relabel a rack that is still showing the previous product.
            shownTag: null,
            position: null,
            columns: 0,
            lines: 0,
            tagCol: 0,
            tagLine: 0,
            rackPositions: [],
            history: [],
            selectedHistoryIndex: 0,
            dialogDeleteEntry: false,
            entryToDelete: null,
            chartOptions: {
                title: {
                    text: ""
                },
                xAxis: {
                    max: 10,
                    min: 0
                },
                yAxis: {
                    max: 10,
                    min: 0
                },
                series: [{
                    data: [] // sample data
                }],
            },
        }
    },
    computed: {
        tagOptions() {
            return this.tags.map((tag) => ({ ...tag, label: this.labelFor(tag) }));
        },
        shownTagLabel() {
            return this.shownTag ? this.labelFor(this.shownTag) : "";
        },
        occupiedPositions() {
            return this.rackPositions.filter(pos => pos.occupied).length
        },
        rackGridStyle() {
            return {
                gridTemplateColumns: `repeat(${this.columns}, 1fr)`,
                gridTemplateRows: `repeat(${this.lines}, 1fr)`
            }
        }
    },
    methods: {
        redrawChart(x,y, maxX, maxY, roomName, serieName) {
            this.chartOptions.title.text = roomName;
            this.chartOptions.xAxis.max = maxX;
            this.chartOptions.yAxis.max = maxY;
            this.chartOptions.series[0].data = [
                {
                    x: x,
                    y: y,
                    color: '#888888',
                    name: serieName
                },
            ]
        },
        generateRackPositions(columns, lines) {
            const positions = []
            const alphabet = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ'

            for (let r = 1; r <= lines; r++) {        // start from 1
                for (let c = 1; c <= columns; c++) {    // start from 1
                    positions.push({
                        row: r,
                        col: c,
                        label: `${alphabet[r - 1]}${c}`,    // A starts at row 1
                        occupied: false,
                        item: null
                    })
                }
            }

            this.rackPositions = positions
        },

        // Marks the slot the product was found in. This used to label the cell with
        // `Item #<random>` left over from the mock-up, which told the operator nothing.
        markOccupied(row, col) {
            const position = this.rackPositions.find(p => p.row === row && p.col === col)
            if (!position) return

            position.occupied = true
            // The cell is small, so the description wins when there is one; the EPC is the fallback.
            position.item = (this.shownTag && this.shownTag.description) || this.shownTag?.epc || ""
        },

        labelFor(tag) {
            if (!tag) return "";
            return tag.description ? `${tag.epc} — ${tag.description}` : tag.epc;
        },

        getPositionClass(position) {
            return {
                'position-occupied': position.occupied,
                'position-empty': !position.occupied
            }
        },

        optimizeLayout() {
            this.showSnackbar('Layout optimization completed', 'info')
        },
        clearAll() {
            this.rackPositions.forEach(pos => {
                pos.occupied = false
                pos.item = null
            })
            this.showSnackbar('All positions cleared', 'warning')
        },
        // generateReport() {
        //     this.showSnackbar('Report generated successfully', 'success')
        // },
        showSnackbar(text, color = 'success') {
            this.snackbarText = text
            this.snackbarColor = color
            this.snackbar = true
        },
        getTags() {
            api.get("/tags/all", { timeout: 5000 })
                .then((response) => {
                    this.tags = response.data;
                })
                .catch((error) => {
                    console.log(error);
                    this.loadingTags = false;
                });
        },

        getPosition() {
            this.history = [];
            this.selectedHistoryIndex = 0;
            this.shownTag = this.tagSelected;

            api.get("/rackPositions/tags/" + this.tagSelected.epc + "/position", { timeout: 5000 })
                .then((response) => {
                    this.applyPosition(response.data);
                    this.getHistory();
                })
                .catch((error) => {
                    console.log(error);
                    // 404 here means the tag has no registrations at all (or the last one was just
                    // deleted) - clear the view rather than leaving the previous tag's layout up.
                    this.clearPosition();
                });
        },

        clearPosition() {
            this.position = null;
            this.shownTag = null;
            this.history = [];
            this.rackPositions = [];
            this.showRackLayout = false;
            this.rackName = "";
        },

        // The rest of the history list (older entries) is fetched separately so "where is it now"
        // still answers instantly even if the tag has a long history.
        getHistory() {
            api.get("/rackPositions/tags/" + this.tagSelected.epc + "/history", { timeout: 5000 })
                .then((response) => {
                    this.history = response.data;
                    this.selectedHistoryIndex = 0;
                })
                .catch((error) => {
                    console.log(error);
                    this.history = [];
                });
        },

        // Redraws the grid and the floor-plan chart for one position entry - shared by "current
        // position" and by picking an older entry from the history list below.
        applyPosition(entry) {
            this.position = entry;
            this.columns = entry.rackColumns;
            this.lines = entry.rackLines;
            this.rackName = entry.rackName;
            this.tagCol = entry.column;
            this.tagLine = entry.line;

            this.generateRackPositions(this.columns, this.lines);
            this.markOccupied(this.tagLine, this.tagCol);
            this.redrawChart(
                entry.rackPosX,
                entry.rackPosY,
                entry.roomWidth,
                entry.roomLength,
                entry.roomName,
                this.rackName
            );
            this.showRackLayout = true;
        },

        showHistoryEntry(index) {
            const entry = this.history[index];
            if (entry) this.applyPosition(entry);
        },

        confirmDeleteEntry(entry) {
            this.entryToDelete = entry;
            this.dialogDeleteEntry = true;
        },

        deleteEntry() {
            api.delete("/rackPositions/tags/" + this.entryToDelete.id)
                .then(() => {
                    this.dialogDeleteEntry = false;
                    this.entryToDelete = null;
                    // Re-read from the API rather than splicing locally: deleting the newest entry
                    // changes what "current position" is, and the layout above has to follow.
                    this.getPosition();
                })
                .catch((error) => {
                    console.log(error);
                    this.dialogDeleteEntry = false;
                });
        },

        formatDate(value) {
            return new Date(value).toLocaleString();
        }

    },
    mounted() {
        this.getTags();
    }
}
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
    /* grid-template-columns: 1fr 1fr; */
    /* grid-template-rows: 1fr 1fr; */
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

.rack-actions {
    text-align: center;
    border-top: 1px solid #e0e0e0;
    padding-top: 16px;
}
</style>