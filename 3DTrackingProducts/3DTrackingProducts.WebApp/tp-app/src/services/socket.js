import VueSignalR from '@latelier/vue-signalr';

export function ConfigureSocket(Vue) {
  // Initialize VueSignalR with server endpoint
  Vue.use(VueSignalR, 'http://localhost:5115/loghub');
}