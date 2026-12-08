using Contracts.DTOs.booking;
using Contracts.Enums;
using DAL.Data;
using DAL.Interfaces;
using DAL.Models;
using Microsoft.EntityFrameworkCore;


namespace DAL.Repos
{
    public class BookingRepo : IBookingRepo
    {
        private readonly ApartmentBookingContext _context;

        public BookingRepo(ApartmentBookingContext context)
        {
            _context = context;
        }


        public async Task AddBookingAsync(Booking booking)
        {
            await _context.AddAsync(booking);

            await _context.SaveChangesAsync();
        }

        public async Task<Booking?> GetByIdAsync(int bookingId)
        {
            return await _context.Bookings
                .FindAsync(bookingId);
        }

        public async Task<(List<TenantBookingHistoryItem> Items, int Count)> GetTenantHistoryWithCountAsync(
            int tenantId,
            TenantBookingHistoryParams filterParams)
        {
            var query = _context.Bookings
                .AsNoTracking()
                .Where(b => b.TenantId == tenantId);

            if (filterParams.Status != null)
                query = query.Where(b => b.Status == filterParams.Status.Value);

            int count = await query.CountAsync();

            var items = await query
                .Include(b => b.Apartment)
                    .ThenInclude(a => a.City)
                        .ThenInclude(c => c.Governorate)
                .Include(b => b.Apartment.ApartmentImages)
                .OrderByDescending(b => b.CreatedAt)
                .Skip((filterParams.Page - 1) * filterParams.PageSize)
                .Take(filterParams.PageSize)
                .Select(b => new TenantBookingHistoryItem
                {
                    BookingId = b.BookingId,
                    ApartmentId = b.ApartmentId,
                    ApartmentTitle = b.Apartment.Title,
                    Governorate = b.Apartment.City.Governorate.NameEn,
                    City = b.Apartment.City.NameEn,
                    Address = b.Apartment.Address,
                    TotalPrice = b.TotalPrice,
                    StartDate = b.StartDate,
                    EndDate = b.EndDate,
                    Status = b.Status,
                    CreatedAt = b.CreatedAt,
                    UpdatedAt = b.UpdatedAt,
                    CoverImageUrl = b.Apartment.ApartmentImages
                        .Where(i => i.IsCover)
                        .Select(i => i.Path)
                        .FirstOrDefault()
                })
                .ToListAsync();

            return (items, count);
        }

        public async Task<bool> IsApprovedApartmentBookingInDateAsync(int apartmentId, DateOnly startDate, DateOnly endDate)
        {
            return await _context.Bookings
                .AsNoTracking()
                .AnyAsync(b =>
                    b.ApartmentId == apartmentId &&
                    b.Status == BookingStatus.Approved &&
                    b.StartDate <= endDate &&
                    b.EndDate >= startDate);
        }

        public async Task UpdateBookingAsync(Booking booking)
        {
            await _context.SaveChangesAsync();
        }

        public async Task<bool> HasPendingModificationRequestAsync(int bookingId)
        {
            return await _context.BookingModificationRequests
                .AsNoTracking()
                .AnyAsync(r => r.BookingId == bookingId && r.Status == BookingModificationRequestStatus.Pending);
        }

        public async Task<bool> IsApprovedApartmentBookingInDateExcludingBookingAsync(
            int apartmentId,
            int bookingId,
            DateOnly startDate,
            DateOnly endDate)
        {
            return await _context.Bookings
                .AsNoTracking()
                .AnyAsync(b =>
                    b.ApartmentId == apartmentId &&
                    b.BookingId != bookingId &&
                    b.Status == BookingStatus.Approved &&
                    b.StartDate <= endDate &&
                    b.EndDate >= startDate);
        }

        public async Task AddBookingModificationRequestAsync(BookingModificationRequest request)
        {
            await _context.BookingModificationRequests.AddAsync(request);
            await _context.SaveChangesAsync();
        }

        public async Task<(List<OwnerBookingRequestItem> Items, int Count)> GetOwnerRequestsWithCountAsync(
            int ownerId,
            OwnerBookingRequestParams filterParams)
        {
            var query = _context.Bookings
                .AsNoTracking()
                .Where(b => b.Apartment.OwnerId == ownerId)
                .Where(b => b.Status == BookingStatus.Pending);


            int count = await query.CountAsync();

            var items = await query
                .Include(b => b.Apartment.ApartmentImages)
                .Include(b => b.Tenant)
                .OrderByDescending(b => b.CreatedAt)
                .Skip((filterParams.Page - 1) * filterParams.PageSize)
                .Take(filterParams.PageSize)
                .Select(b => new OwnerBookingRequestItem
                {
                    BookingId = b.BookingId,
                    ApartmentId = b.ApartmentId,
                    ApartmentTitle = b.Apartment.Title,
                    TenantId = b.TenantId,
                    TenantName = $"{b.Tenant.FirstName} {b.Tenant.LastName}",
                    TenantPhone = b.Tenant.Phone,
                    TotalPrice = b.TotalPrice,
                    StartDate = b.StartDate,
                    EndDate = b.EndDate,
                    Status = b.Status,
                    CreatedAt = b.CreatedAt,
                    UpdatedAt = b.UpdatedAt,
                    CoverImageUrl = b.Apartment.ApartmentImages
                        .Where(i => i.IsCover)
                        .Select(i => i.Path)
                        .FirstOrDefault()
                })
                .ToListAsync();

            return (items, count);
        }

        public async Task<(List<OwnerModificationRequestItem> Items, int Count)> GetOwnerModificationRequestsWithCountAsync(
            int ownerId,
            OwnerModificationRequestParams filterParams)
        {
            var query = _context.BookingModificationRequests
                .AsNoTracking()
                .Where(r => r.Status == BookingModificationRequestStatus.Pending)
                .Where(r => r.Booking.Apartment.OwnerId == ownerId)
                .Where(r => r.Booking.Status == BookingStatus.Approved);

            int count = await query.CountAsync();

            var items = await query
                .Include(r => r.Booking)
                    .ThenInclude(b => b.Apartment)
                        .ThenInclude(a => a.ApartmentImages)
                .Include(r => r.Booking.Tenant)
                .OrderByDescending(r => r.CreatedAt)
                .Skip((filterParams.Page - 1) * filterParams.PageSize)
                .Take(filterParams.PageSize)
                .Select(r => new OwnerModificationRequestItem
                {
                    RequestId = r.RequestId,
                    BookingId = r.BookingId,
                    ApartmentId = r.Booking.ApartmentId,
                    ApartmentTitle = r.Booking.Apartment.Title,
                    TenantId = r.Booking.TenantId,
                    TenantName = $"{r.Booking.Tenant.FirstName} {r.Booking.Tenant.LastName}",
                    TenantPhone = r.Booking.Tenant.Phone,
                    CurrentStartDate = r.Booking.StartDate,
                    CurrentEndDate = r.Booking.EndDate,
                    CurrentTotalPrice = r.Booking.TotalPrice,
                    NewStartDate = r.NewStartDate,
                    NewEndDate = r.NewEndDate,
                    NewTotalPrice = r.NewTotalPrice,
                    Status = r.Status,
                    CreatedAt = r.CreatedAt,
                    CoverImageUrl = r.Booking.Apartment.ApartmentImages
                        .Where(i => i.IsCover)
                        .Select(i => i.Path)
                        .FirstOrDefault()
                })
                .ToListAsync();

            return (items, count);
        }

        public async Task<BookingModificationRequest?> GetModificationRequestByIdAsync(int requestId)
        {
            return await _context.BookingModificationRequests
                .Include(r => r.Booking)
                    .ThenInclude(b => b.Apartment)
                .FirstOrDefaultAsync(r => r.RequestId == requestId);
        }

        public async Task UpdateBookingModificationRequestAsync(BookingModificationRequest request)
        {
            await _context.SaveChangesAsync();
        }

        public async Task RejectPendingOverlappingBookingsAsync(
            int apartmentId,
            int excludedBookingId,
            DateOnly startDate,
            DateOnly endDate)
        {
            await _context.Bookings
                .Where(b =>
                    b.BookingId != excludedBookingId &&
                    b.ApartmentId == apartmentId &&
                    b.Status == BookingStatus.Pending &&
                    b.StartDate <= endDate &&
                    b.EndDate >= startDate)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(b => b.Status, BookingStatus.Rejected)
                    .SetProperty(b => b.UpdatedAt, DateTime.UtcNow));
        }

        public async Task RejectPendingOverlappingModificationRequestsAsync(
            int apartmentId,
            DateOnly startDate,
            DateOnly endDate)
        {
            await _context.BookingModificationRequests
                .Where(r =>
                    r.Status == BookingModificationRequestStatus.Pending &&
                    r.Booking.ApartmentId == apartmentId &&
                    r.NewStartDate <= endDate &&
                    r.NewEndDate >= startDate)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(r => r.Status, BookingModificationRequestStatus.Rejected));
        }

        public async Task RejectPendingModificationRequestsAsync(int bookingId)
        {
            await _context.BookingModificationRequests
                .Where(r =>
                    r.BookingId == bookingId &&
                    r.Status == BookingModificationRequestStatus.Pending)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(r => r.Status, BookingModificationRequestStatus.Rejected));
        }

        public Task CompleteApprovedBookingsAsync()
        {
            return CompleteApprovedBookingsAsync(DateOnly.FromDateTime(DateTime.UtcNow));
        }

        public async Task CompleteApprovedBookingsAsync(DateOnly currentDate)
        {
            DateTime updatedAt = DateTime.UtcNow;

            await _context.Bookings
                .Where(b =>
                    b.Status == BookingStatus.Approved &&
                    b.EndDate < currentDate)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(b => b.Status, BookingStatus.Completed)
                    .SetProperty(b => b.UpdatedAt, updatedAt));
        }

        public Task RejectOldPendingBookingsAsync()
        {
            return RejectOldPendingBookingsAsync(DateOnly.FromDateTime(DateTime.UtcNow));
        }

        public async Task RejectOldPendingBookingsAsync(DateOnly currentDate)
        {
            DateTime updatedAt = DateTime.UtcNow;

            await _context.Bookings
                .Where(b =>
                    b.Status == BookingStatus.Pending &&
                    b.StartDate <= currentDate)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(b => b.Status, BookingStatus.Rejected)
                    .SetProperty(b => b.UpdatedAt, updatedAt));
        }

        public Task RejectOldPendingModificationRequestsAsync()
        {
            return RejectOldPendingModificationRequestsAsync(DateOnly.FromDateTime(DateTime.UtcNow));
        }

        public async Task RejectOldPendingModificationRequestsAsync(DateOnly currentDate)
        {
            await _context.BookingModificationRequests
                .Where(r =>
                    r.Status == BookingModificationRequestStatus.Pending &&
                    r.NewStartDate <= currentDate)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(r => r.Status, BookingModificationRequestStatus.Rejected));
        }

        public Task RejectModificationRequestsForStartedBookingsAsync()
        {
            return RejectModificationRequestsForStartedBookingsAsync(DateOnly.FromDateTime(DateTime.UtcNow));
        }

        public async Task RejectModificationRequestsForStartedBookingsAsync(DateOnly currentDate)
        {
            await _context.BookingModificationRequests
                .Where(r =>
                    r.Status == BookingModificationRequestStatus.Pending &&
                    r.Booking.Status == BookingStatus.Approved &&
                    r.Booking.StartDate <= currentDate)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(r => r.Status, BookingModificationRequestStatus.Rejected));
        }
    }
}
