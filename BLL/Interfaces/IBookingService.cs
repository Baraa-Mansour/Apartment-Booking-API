using Contracts.DTOs;
using Contracts.DTOs.booking;

namespace BLL.Interfaces
{
    public interface IBookingService
    {
        public Task CreateBookingAsync(int userId, CreateBookingRequest request);
        public Task CancelBookingAsync(int userId, int bookingId);
        public Task RejectBookingAsync(int bookingId, int ownerId);
        public Task ApproveBookingAsync(int bookingId, int ownerId);
        public Task<(List<TenantBookingHistoryItem> Items, int Count)> GetTenantHistoryAsync(
            int tenantId,
            TenantBookingHistoryParams filterParams);
        public Task CreateBookingModificationRequestAsync(int userId, int bookingId, CreateBookingModificationRequest request);
        public Task<(List<OwnerBookingRequestItem> Items, int Count)> GetOwnerRequestsAsync(
            int ownerId,
            OwnerBookingRequestParams filterParams);
        public Task<(List<OwnerModificationRequestItem> Items, int Count)> GetOwnerModificationRequestsAsync(
            int ownerId,
            OwnerModificationRequestParams filterParams);
        public Task RejectBookingModificationRequestAsync(int requestId, int ownerId);
        public Task ApproveBookingModificationRequestAsync(int requestId, int ownerId);
        public Task CompleteApprovedBookingsAsync();
        public Task CompleteApprovedBookingsAsync(DateOnly currentDate);
        public Task RejectOldPendingBookingsAsync();
        public Task RejectOldPendingBookingsAsync(DateOnly currentDate);
        public Task RejectOldPendingModificationRequestsAsync();
        public Task RejectOldPendingModificationRequestsAsync(DateOnly currentDate);
        public Task RejectModificationRequestsForStartedBookingsAsync();
        public Task RejectModificationRequestsForStartedBookingsAsync(DateOnly currentDate);
    }
}
