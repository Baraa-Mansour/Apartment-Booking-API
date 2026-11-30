using BLL.Interfaces;
using FirebaseAdmin.Messaging;
using Microsoft.Extensions.Logging;


namespace BLL.Services
{
    public class FakeNotificationService : INotificationService
    {
        private readonly ILogger<FakeNotificationService> _logger;

        public FakeNotificationService(ILogger<FakeNotificationService> logger)
        {
            _logger = logger;
        }

        public async Task SendNotificationAsync(string token, string title, string body)
        {
            var message = new Message
            {
                Topic = "Test",
                Notification = new Notification { Title = title, Body = body },
            };

            var response = await FirebaseMessaging.DefaultInstance.SendAsync(message, dryRun: true);

            _logger.LogInformation(message: response);
        }
    }
}
