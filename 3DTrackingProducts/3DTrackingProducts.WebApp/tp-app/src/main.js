import Vue from 'vue'
import App from './App.vue'
import vuetify from './plugins/vuetify'
import router from './router'
import store from './store'

Vue.config.productionTip = false

router.beforeEach(function(to, from, next) {
  if ((to.path !== '/login' && to.path !== 'login') && !store.getters.isAuthenticated) {
      next({
          path: '/login'
      })
  } else if ((to.path === '/login' || to.path === 'login') && store.getters.isAuthenticated) {
      next({ path: '/' })
  } 
  else {
      next()
  }
})

new Vue({
  vuetify,
  router,
  store,
  render: h => h(App)
}).$mount('#app')
