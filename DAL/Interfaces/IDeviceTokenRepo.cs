using DAL.Models;

namespace DAL.Interfaces
{
    public interface IDeviceTokenRepo
    {
        public Task DeleteAllDeviceTokensAsync(int userId);
        public Task AddDeviceTokenAsync(DeviceToken deviceToken);
    }
}
