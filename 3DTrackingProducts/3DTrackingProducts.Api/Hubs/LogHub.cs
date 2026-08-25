using Microsoft.AspNetCore.SignalR;

namespace _3DTrackingProducts.Api.Hubs
{
	public class LogHub : Hub
	{
        public async Task CreatedPosition(string? epc)
        {
            //await Clients.All.SendAsync("ReceiveMessage", epc);
        }
    }
}

