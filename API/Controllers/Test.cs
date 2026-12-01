using BLL.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [Route("api/test")]
    [ApiController]
    public class Test : ControllerBase
    {
        private readonly INotificationSender _notificationService;
        public Test(INotificationSender notificationService)
        {
            _notificationService = notificationService;
        }

        [HttpGet("notification")]
        public async Task<ActionResult> TestNotifications()
        {
            await _notificationService.SendNotificationAsync("test-token", "test-title", "test-body");

            return NoContent();
        }
    }
}
