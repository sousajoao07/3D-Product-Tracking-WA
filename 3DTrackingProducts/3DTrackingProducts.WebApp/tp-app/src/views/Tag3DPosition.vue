<template>
  <v-container fluid>
    <v-row>
      <v-col cols="12" md="6">
        <highcharts :options="chartOptions"></highcharts>
      </v-col>
    </v-row>
  </v-container>
</template>
<script>
export default {
  data() {
    return {
      chartOptions: {
        chart: {
          
          renderTo: "container",
          margin: 100,
          type: "scatter3d",
          animation: false,
          options3d: {
            enabled: true,
            alpha: 10,
            beta: 65,
            depth: 500,
            viewDistance: 5,
            fitToPlot: false,
            frame: {
              bottom: { size: 1, color: "rgba(0,0,0,0.02)" },
              back: { size: 1, color: "rgba(0,0,0,0.04)" },
              side: { size: 1, color: "rgba(0,0,0,0.06)" },
            },
          },
        },
        title: {
          text: "3D Tracking Position",
        },
        subtitle: {
          text: "Click and drag the plot area to rotate in space",
        },
        plotOptions: {
          scatter: {
            width: 10,
            height: 10,
            depth: 10,
          },
        },
        yAxis: {
          min: 0,
          max: 10,
          title: null,
        },
        xAxis: {
          min: 0,
          max: 10,
          gridLineWidth: 1,
        },
        zAxis: {
          min: 0,
          max: 10,
          showFirstLabel: false,
        },
        legend: {
          enabled: false,
        },
        series: [
          {
            name: "Data",
            colorByPoint: true,
            accessibility: {
              exposeAsGroupOnly: true,
            },
            lineWidth: 2,
            data: [
              [2, 8, 1],
              [6, 0, 6],

            ],
          },
        ],
      },
    };
  },
};
</script>