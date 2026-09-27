<template>
    <v-data-table :headers="headers" :items="logs" :items-per-page="5" class="elevation-1"
        :loading="loadingLogs === true ? true : false" sort-by="timestamp" :sort-desc="true">
        <template v-slot:top>
            <v-toolbar flat>
                <v-toolbar-title>{{ $route.name }}</v-toolbar-title>
                <v-dialog v-model="dialogDelete" max-width="500px">
                    <v-card>
                        <v-card-title class="text-h5">{{ deleteMessage }}</v-card-title>
                        <v-card-actions>
                            <v-spacer></v-spacer>
                            <v-btn color="primary" text @click="closeDelete">Cancel</v-btn>
                            <v-btn color="primary" text @click="deleteLogConfirm">OK</v-btn>
                            <v-btn color="primary" text @click="deleteAllLogsFromTagConfirm">Delete All Logs With this
                                Tag</v-btn>
                            <v-spacer></v-spacer>
                        </v-card-actions>
                    </v-card>
                </v-dialog>
            </v-toolbar>
        </template>

        <template v-slot:[`item.actions`]="{ item }">
            <v-icon small @click="deleteLog(item)"> mdi-delete </v-icon>
        </template>
    </v-data-table>
</template>

<script>
import api from "../services/api";
import { onLogsChanged } from "../services/socket";

export default {
    name: "TagLogs",

    data() {
        return {
            deleteMessage: "Are you sure you want to delete this log?",
            dialog: false,
            dialogDelete: false,
            search: "",
            logs: [],
            loadingLogs: true,
            // Removes the hub handler on destroy; null while unsubscribed or if the hub is down.
            stopLiveUpdates: null,
            refreshQueued: false,
            destroyed: false,
            selectedLog: {
                id: "",
                tagEPC: "",
            }
        };
    },
    computed: {
        headers() {
            return [
                {
                    text: "RSSI",
                    align: "start",
                    sortable: false,
                    value: "rssi",
                },
                {
                    text: "IP",
                    align: "start",
                    sortable: true,
                    value: "ipAddress",
                },
                {
                    text: "Angle",
                    align: "start",
                    sortable: true,
                    value: "angle",
                },
                {
                    text: "TAG EPC",
                    align: "start",
                    sortable: true,
                    value: "tagEPC",
                },
                {
                    text: "Timestamp",
                    align: "start",
                    sortable: true,
                    value: "timestamp",
                },
                {
                    text: "Actions",
                    align: "end",
                    sortable: false,
                    value: "actions"
                }
            ];
        },
    },
    methods: {
        /// A reader posts batches several times a second, and GET /logs/all returns the whole
        /// table - so notifications are collapsed into at most one refetch every two seconds
        /// instead of one per batch.
        queueRefresh() {
            if (this.refreshQueued) return;

            this.refreshQueued = true;
            setTimeout(() => {
                this.refreshQueued = false;
                if (!this.destroyed) this.getLogs();
            }, 2000);
        },

        subscribeToLiveUpdates() {
            onLogsChanged(() => this.queueRefresh())
                .then((stop) => {
                    // The view may already have been left while the connection was starting.
                    if (this.destroyed) stop();
                    else this.stopLiveUpdates = stop;
                })
                .catch((error) => {
                    // Live updates are optional: without the hub the table still loads, it just
                    // needs a manual reload to show new reads.
                    console.log("Live log updates unavailable:", error);
                });
        },

        getLogs() {
            api.get("/logs/all", { timeout: 5000 })
                .then((response) => {
                    console.log(response.data);
                    this.logs = response.data;
                }).catch((error) => {
                    console.log(error);
                    this.loadingLogs = false;
                })
        },
        deleteLog(log) {
            console.log(log.id);
            this.selectedLog = Object.assign({}, log);
            this.dialogDelete = true;
        },
        deleteLogConfirm() {
            api.delete("/logs/" + this.selectedLog.id)
                .then((response) => {
                    console.log(response);
                    this.getLogs();
                    this.closeDelete();
                })
                .catch((error) => {
                    console.log(error);
                });
        },
        deleteAllLogsFromTagConfirm() {
            api.delete("/tags/" + this.selectedLog.tagEPC + "/logs")
                .then((response) => {
                    console.log(response);
                    this.getLogs();
                    this.closeDelete();
                })
                .catch((error) => {
                    console.log(error);
                });
        },
        closeDelete() {
            this.dialogDelete = false;
        },
    },
    watch: {
        logs() {
            if (this.logs.length > 0) {
                this.loadingLogs = false;
            }
        }
    },
    mounted() {
        this.getLogs();
        this.subscribeToLiveUpdates();
    },
    beforeDestroy() {
        this.destroyed = true;
        if (this.stopLiveUpdates) this.stopLiveUpdates();
    },
};
</script>