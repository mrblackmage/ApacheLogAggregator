using Microsoft.AspNetCore.SignalR;

namespace ApacheLogAggregator.Api.Hubs
{
    public class ProgressHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            await Clients.Caller.SendAsync("Connected", Context.ConnectionId);
            await base.OnConnectedAsync();
        }
    }
}
