<template>
    <v-container fluid>
        <v-row>
            <v-col cols="20" md="4">
                <form ref="form" @submit.prevent="getPosition()">
                    <v-combobox v-model="tagSelected" :items="tags" item-value="epc" item-text="epc"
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
    </v-container>
</template>

<script>
import api from "../services/api";
export default {
    data() {
        return {
            showRackLayout: false,
            rackName: "",
            tags: [],
            tagSelected: null,
            position: null,
            columns: 0,
            lines: 0,
            tagCol: 0,
            tagLine: 0,
            rackPositions: [],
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

        togglePosition(row, col) {
            console.log(row, col);
            const position = this.rackPositions.find(p => p.row === row && p.col === col)
            console.log(this.rackPositions);
            if (position) {
                if (position.occupied) {
                    position.occupied = false
                    position.item = null
                    this.showSnackbar(`Position ${position.label} cleared`, 'warning')
                } else {
                    position.occupied = true
                    position.item = `Item #${Math.floor(Math.random() * 100)}`
                    this.showSnackbar(`Position ${position.label} occupied`, 'success')
                }
            }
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
            api.get("/rackPositions/tags/" + this.tagSelected.epc + "/position", { timeout: 5000 })
                .then((response) => {
                    this.position = response.data;
                    // set matrix size from API
                    this.columns = this.position.rackColumns;
                    this.lines = this.position.rackLines;
                    this.rackName = this.position.rackName;
                    this.tagCol = this.position.column;
                    this.tagLine = this.position.line;

                    // generate positions
                    this.generateRackPositions(this.columns, this.lines);
                    this.togglePosition(this.tagLine, this.tagCol);
                    this.redrawChart(
                        this.position.rackPosX, 
                        this.position.rackPosY, 
                        this.position.roomWidth, 
                        this.position.roomLength, 
                        this.position.roomName,
                        this.rackName
                    );
                    this.showRackLayout = true;
                })
                .catch((error) => {
                    console.log(error);
                    this.loadingTags = false;
                });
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