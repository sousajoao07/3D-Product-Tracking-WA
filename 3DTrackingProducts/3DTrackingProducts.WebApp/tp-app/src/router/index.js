import Vue from 'vue'
import VueRouter from 'vue-router'

import HomeView from '../views/Home.vue'
import LoginView from '../views/Login.vue'
import DashboardView from '../views/Dashboard.vue'
import UsersView from '../views/Users.vue'
import TagsView from '../views/Tags.vue'
import CategoriesView from '../views/Categories.vue'
import LogsView from '../views/Logs.vue'

Vue.use(VueRouter)

const routes = [
  {
    path: '/',
    name: 'Home',
    component: HomeView,
    children: [
      {
        path: '',
        name: 'Dashboard',
        component: DashboardView
      },
      {
        path: '/Users',
        name: 'Users',
        component: UsersView
      },
      {
        path: '/Tags',
        name: 'Tags',
        component: TagsView
      },
      {
        path: '/Categories',
        name: 'Categories',
        component: CategoriesView
      },
      {
        path: '/Logs',
        name: 'Logs',
        component: LogsView
      }
    ]
  },
  {
    path: '/Login',
    name: 'Login',
    component: LoginView
  },
]

const router = new VueRouter({
  mode: 'history',
  base: process.env.BASE_URL,
  routes
})

export default router
