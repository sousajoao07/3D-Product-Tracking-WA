import Vue from 'vue'
import VueRouter from 'vue-router'

import DashboardView from '../views/Dashboard.vue';
import LoginView from '../views/Login.vue'

Vue.use(VueRouter)

const routes = [
  {
    path: '',
    name: 'Dashboard',
    component: DashboardView
  },
  {
    path: '/login',
    name: 'login',
    component: LoginView
  },
]

const router = new VueRouter({
  mode: 'history',
  base: process.env.BASE_URL,
  routes
})

export default router
