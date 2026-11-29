using DAL.Data;
using DAL.Interfaces;
using DAL.Models;
using Microsoft.EntityFrameworkCore;

namespace DAL.Repos
{
    public class DeviceTokenRepo : IDeviceTokenRepo
    {
        private readonly ApartmentBookingContext _context;

        public DeviceTokenRepo(ApartmentBookingContext context)
        {
            _context = context;
        }

        public async Task DeleteAllDeviceTokensAsync(int userId)
        {
            await _context.DeviceTokens
                .Where(x => x.UserId == userId)
                .ExecuteDeleteAsync();
        }

        public async Task AddDeviceTokenAsync(DeviceToken deviceToken)
        {
            await _context.DeviceTokens.AddAsync(deviceToken);
            await _context.SaveChangesAsync();
        }
    }
}
