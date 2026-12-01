namespace BLL.Interfaces
{
    public interface INotificationSender
    {
        public Task SendNotificationAsync(string token, string title, string body);
    }
}
