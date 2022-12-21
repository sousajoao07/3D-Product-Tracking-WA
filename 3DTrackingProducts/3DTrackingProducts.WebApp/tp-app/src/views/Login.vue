<template>
         <v-container fluid fill-height>
            <v-layout align-center justify-center>
               <v-flex xs12 sm8 md4>
                  <v-card class="elevation-12">
                     <v-toolbar dark color="primary">
                        <v-toolbar-title>Login</v-toolbar-title>
                     </v-toolbar>
                     <v-card-text>
                     <form ref="form" @submit.prevent="login()">
                            <v-text-field
                              v-model="user.email"
                              name="username"
                              label="Username"
                              type="text"
                              placeholder="username"
                              required
                           ></v-text-field>
                           
                            <v-text-field
                              v-model="user.password"
                              name="password"
                              label="Password"
                              type="password"
                              placeholder="password"
                              required
                           ></v-text-field>
                           <v-btn type="submit" class="mt-4" color="primary" value="log in">Login</v-btn>
                      </form>
                      
                     </v-card-text>

                     <v-alert v-if="showAlert" v-bind:type="alertType">
                         {{alertMessage}}
                      </v-alert>

                  </v-card>
                
               </v-flex>
            </v-layout>
         </v-container>
</template>

<script>
import axios from 'axios'

export default {
  name: "MyLogin",
  data() {
    return {
       user:{
         email: "",
         password: "",
       },
       showAlert:false,
       alertType: "",
       alertMessage: ""
    };
  },

  methods: {
    login(){
      if(!this.isAuthenticated){
         axios.post('https://localhost:7168/api/auth/signIn',this.user)
         .then(response=>{
            console.log(response);
            this.showAlert = true;
            this.alertType = "success";
            this.alertMessage = "Login Successful";
            this.startAlertTimeout();
         })
         .catch(error=>{
            console.log(error);
            this.showAlert = true;
            this.alertType = "error";
            this.alertMessage = "Error in Login";
            this.startAlertTimeout();
         })
      }      
    },

   startAlertTimeout(){
      setTimeout(() => {
         this.showAlert = false;
         //push to dashboard
      }, 3000);           
   }

   }
}
</script>