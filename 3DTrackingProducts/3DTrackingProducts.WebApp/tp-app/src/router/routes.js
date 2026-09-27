import HomeView from '../views/Home.vue'
import LoginView from '../views/Login.vue'
import DashboardView from '../views/Dashboard.vue'
import UsersView from '../views/Users.vue'
import TagsView from '../views/Tags.vue'
import CategoriesView from '../views/Categories.vue'
import LogsView from '../views/Logs.vue'
import RoomsView from '../views/Rooms.vue'
import ControlTagsView from '../views/ControlTags.vue'
import RacksManagerView from '../views/RacksManager.vue'
import RackPositionsView from '../views/RackPositions.vue'
import RackLayoutView from '../views/RackLayout.vue'
import RoomLayoutView from '../views/RoomLayout.vue'
import TagPositionsView from '../views/TagPositions.vue'
import ScanProductView from '../views/ScanProduct.vue'
import CalibrationView from '../views/Calibration.vue'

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
          path: '/Racks',
          name: 'Racks',
          component: RacksManagerView
        },
         {
          path: '/Racks/:rackId/Positions',
          name: 'Rack Positions',
          component: RackPositionsView
        },
        {
          path: '/Racks/:rackId/Layout',
          name: 'Rack Layout',
          component: RackLayoutView
        },
        {
          path: '/RoomLayout',
          name: 'Room Layout',
          component: RoomLayoutView
        },
        { 
          path: '/Scan',
          name: 'Scan Product',
          component: ScanProductView
        },
        {
          path: '/Calibration',
          name: 'Calibration',
          component: CalibrationView
        },
        {
          path: '/TagPositions',
          name: 'Tag Positions',
          component: TagPositionsView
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
  
        },
        {
          path: '/Rooms',
          name: 'Rooms',
          component: RoomsView
        },
        {
          path: '/ControlTags',
          name: 'Control Tags',
          component: ControlTagsView
        }
      ]
    },
    {
      path: '/Login',
      name: 'Login',
      component: LoginView
    },
  ]
  
  export default routes;