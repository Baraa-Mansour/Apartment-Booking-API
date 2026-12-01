using BLL.Interfaces;
using FirebaseAdmin.Messaging;
using Microsoft.Extensions.Logging;


namespace BLL.Services
{
    public class FakeNotificationSender : INotificationSender
    {
        private readonly ILogger<FakeNotificationSender> _logger;

        public FakeNotificationSender(ILogger<FakeNotificationSender> logger)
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
