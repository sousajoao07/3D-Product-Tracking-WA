using Microsoft.AspNetCore.SignalR;

namespace _3DTrackingProducts.Api.Hubs
{
    /// <summary>
    /// Pushes a notification to connected browsers whenever reads are stored, so the Logs view can
    /// refresh itself instead of polling GET /logs/all on a timer.
    ///
    /// Traffic is one-way, server to client: the hub deliberately exposes no client-callable
    /// methods. The message carries only how many reads landed - the client refetches the rows it
    /// needs, which keeps the payload small and the hub ignorant of what any view displays.
    /// </summary>
    public class LogHub : Hub
    {
        /// <summary>Name of the event clients subscribe to. Shared so both ends cannot drift apart.</summary>
        public const string LogsChanged = "LogsChanged";
    }
}
