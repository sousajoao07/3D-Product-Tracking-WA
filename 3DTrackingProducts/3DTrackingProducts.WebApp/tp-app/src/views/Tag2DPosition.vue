<template>
 <v-container fluid>
    <v-row>
      <v-col
        cols="12"
        md="6"
      >
    <form ref="form" @submit.prevent="redrawChart()">

              <v-text-field
                v-model="position.IPAddress1"
                name="IP Address 1"
                label="IP Address 1"
                type="text"
                placeholder="IP Address 1"
                required
              ></v-text-field>

              <v-text-field
                v-model="position.IPAddress2"
                name="IP Address 2"
                label="IP Address 2"
                type="text"
                placeholder="IP Address 2"
                required
              ></v-text-field>

                            <v-text-field
                v-model="position.tagEPC"
                name="Tag EPC"
                label="Tag EPC"
                type="text"
                placeholder="Tag EPC"
                required
              ></v-text-field>

             


               <v-text-field
                v-model="position.x"
                name="X position"
                label="X position"
                type="text"
                placeholder="X position"
                required
              ></v-text-field>

              <v-text-field
                v-model="position.y"
                name="Y position"
                label="Y position"
                type="text"
                placeholder="Y position"
                required
              ></v-text-field>

              <v-btn type="submit" class="mt-4" color="primary"
                >Submit</v-btn
              >
            </form>
        </v-col>
        <v-col>
          <highcharts :options="chartOptions"></highcharts>
        </v-col>
        </v-row>
</v-container>
</template>
<script>

export default {
    data() {
      return {
        position:{
          tagEPC:"",
          x: "",
          y: "",
          IPAddress1: "",
          IPAddress2: ""
        },
        chartOptions: {
            title:{
              text: "2D Position"  
            },
          series: [{
            data: [[0,0],[8,8],[28,0]] // sample data
          }],
        }
      }
    },

    methods:{
      redrawChart(){
        this.chartOptions.series[0].data=[[0,0],[8,8],[28,0]]
      }
  }
}
</script>