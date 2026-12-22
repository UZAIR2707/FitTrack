using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace FitTrack.Web.Hubs;

[Authorize]
public class WorkoutHub : Hub
{
}
