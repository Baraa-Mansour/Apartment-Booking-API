namespace BLL.Interfaces
{
    public interface INotificationService
    {
        public Task SendNotificationAsync(string token, string title, string body);
    }
}
