<template>
 <v-container fluid>
    <v-row>
      <v-col
        cols="12"
        md="6"
      >
    <form ref="form" @submit.prevent="calculatePosition()">

              <v-text-field
                v-model="position.ipaddress1"
                name="IP Address 1"
                label="IP Address 1"
                type="text"
                placeholder="IP Address 1"
                required
              ></v-text-field>

              <v-text-field
                v-model="position.ipaddress2"
                name="IP Address 2"
                label="IP Address 2"
                type="text"
                placeholder="IP Address 2"
                required
              ></v-text-field>

                            <v-text-field
                v-model="position.epc"
                name="Tag EPC"
                label="Tag EPC"
                type="text"
                placeholder="Tag EPC"
                required
              ></v-text-field>

               <v-text-field
                v-model="position.real_x"
                name="X position"
                label="X position"
                type="text"
                placeholder="X position"
                required
              ></v-text-field>

              <v-text-field
                v-model="position.real_y"
                name="Y position"
                label="Y position"
                type="text"
                placeholder="Y position"
                required
              ></v-text-field>

              <v-text-field
                v-model="position.dist_readers"
                name="Distance to readers"
                label="Distance to readers (meters)"
                type="text"
                placeholder="Distance to readers (meters)"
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
import axios from 'axios'

export default {
    data() {
      return {
        position:{
          epc:"",
          real_x: "",
          real_y: "",
          ipaddress1: "",
          ipaddress2: "",
          dist_readers: ""
        },
        chartOptions: {
           chart: {
             plotBackgroundImage: 'https://www.highcharts.com/samples/graphics/skies.jpg'
           },
            title:{
              text: "2D Position"  
            },
          series: [{
            data: [[0,0],[2,4],[4,0]] // sample data
          }],
        },
        xAntenna1:0,
        yAntenna1:0,
        xAntenna2:0,
        yAntenna2:0,
        locx:0,
        locy:0
      }
    },

    methods:{
      redrawChart(){
        this.chartOptions.series[0].data=[[this.xAntenna1,this.yAntenna1],[this.locx, this.locy],[this.xAntenna2, this.yAntenna2]]
      },

      calculatePosition() {
        axios
            .post("https://localhost:7168/api/logs/position", this.position)
            .then((response) => {
                console.log(response.data);
                this.xAntenna1 = response.data.x_1;
                this.xAntenna2 = response.data.x_2;
                this.locx = response.data.locx;
                this.locy = response.data.locY;

                this.redrawChart();
            }).catch((error) => {
                console.log(error)
            })
        },
  }
}
</script>