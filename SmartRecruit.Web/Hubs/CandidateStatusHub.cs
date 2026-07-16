using Microsoft.AspNetCore.SignalR;

namespace SmartRecruit.Web.Hubs;

public class CandidateStatusHub : Hub
{
   
    //Dashboard chỉ nhận thông báo của đúng JD đang xem, không bị nhiễu bởi JD khác
    public async Task JoinJobDescriptionGroup(int jobDescriptionId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"job-{jobDescriptionId}");
    }
}