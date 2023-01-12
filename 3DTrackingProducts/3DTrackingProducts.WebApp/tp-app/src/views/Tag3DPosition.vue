<template>
    <highcharts :options="chartOptions"></highcharts>
</template>
<script>

export default {
    data() {
    return {
      chartOptions: {
          title:{
            text: "3D Position"  
          },
        series: [{
          data: [1,2,3] // sample data
        }]
      }
    }
  }
}
</script>