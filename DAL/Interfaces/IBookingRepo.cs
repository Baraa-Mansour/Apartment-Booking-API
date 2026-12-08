using Contracts.DTOs.booking;
using DAL.Models;

namespace DAL.Interfaces
{
    public interface IBookingRepo
    {
        public Task<bool> IsApprovedApartmentBookingInDateAsync(int apartmentId, DateOnly startDate, DateOnly endDate);
        public Task<Booking?> GetByIdAsync(int bookingId);
        public Task<(List<TenantBookingHistoryItem> Items, int Count)> GetTenantHistoryWithCountAsync(int tenantId, TenantBookingHistoryParams filterParams);
        public Task AddBookingAsync(Booking booking);
        public Task UpdateBookingAsync(Booking booking);
        public Task RejectPendingOverlappingBookingsAsync(int apartmentId, int excludedBookingId, DateOnly startDate, DateOnly endDate);
        public Task RejectPendingOverlappingModificationRequestsAsync(int apartmentId, DateOnly startDate, DateOnly endDate);
        public Task<bool> HasPendingModificationRequestAsync(int bookingId);
        public Task<bool> IsApprovedApartmentBookingInDateExcludingBookingAsync(int apartmentId, int bookingId, DateOnly startDate, DateOnly endDate);
        public Task AddBookingModificationRequestAsync(BookingModificationRequest request);
        public Task<(List<OwnerBookingRequestItem> Items, int Count)> GetOwnerRequestsWithCountAsync(
            int ownerId,
            OwnerBookingRequestParams filterParams);
        public Task<(List<OwnerModificationRequestItem> Items, int Count)> GetOwnerModificationRequestsWithCountAsync(
            int ownerId,
            OwnerModificationRequestParams filterParams);
        public Task<BookingModificationRequest?> GetModificationRequestByIdAsync(int requestId);
        public Task UpdateBookingModificationRequestAsync(BookingModificationRequest request);
        public Task RejectPendingModificationRequestsAsync(int bookingId);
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
