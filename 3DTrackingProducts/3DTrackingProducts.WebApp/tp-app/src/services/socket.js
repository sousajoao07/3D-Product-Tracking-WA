import * as signalR from "@microsoft/signalr";
import { getApiBaseUrl } from "./api";

// Event the API raises after storing reads - see LogHub.LogsChanged. The payload is the number of
// reads that landed; views refetch what they need rather than receiving rows over the hub.
export const LOGS_CHANGED = "LogsChanged";

// One connection shared by the whole app: several views subscribing must not each open a socket.
let connection = null;
let starting = null;

/**
 * The shared hub connection, started on first use.
 *
 * Live updates are a convenience, never a dependency: the API address is configurable per device
 * and the hub may simply be unreachable, so callers are expected to catch and carry on with the
 * data they already fetched.
 */
export function getConnection() {
  if (!connection) {
    connection = new signalR.HubConnectionBuilder()
      .withUrl(`${getApiBaseUrl()}/loghub`)
      .withAutomaticReconnect()
      .build();
  }

  if (!starting) {
    starting = connection.start().catch((error) => {
      // Clear the cached attempt so the next caller retries instead of inheriting this failure.
      starting = null;
      throw error;
    });
  }

  return starting.then(() => connection);
}

/**
 * Subscribes to the "reads landed" notification. Resolves with a function that removes the
 * handler again - call it when the component is destroyed, or handlers pile up on the shared
 * connection every time the view is opened.
 */
export function onLogsChanged(handler) {
  return getConnection().then((hub) => {
    hub.on(LOGS_CHANGED, handler);
    return () => hub.off(LOGS_CHANGED, handler);
  });
}
