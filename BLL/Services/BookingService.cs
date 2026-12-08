using BLL.Exceptions;
using BLL.Interfaces;
using Contracts.DTOs.booking;
using DAL.Interfaces;
using DAL.Models;
using System.ComponentModel.DataAnnotations;
using Contracts.Enums;

namespace BLL.Services
{
    public class BookingService : IBookingService
    {
        private readonly IBookingRepo _bookingRepo;
        private readonly IApartmentRepo _apartmentRepo;
        private readonly IUserRepo _userRepo;
        private readonly IUnitOfWork _unitOfWork;

        public BookingService(IBookingRepo bookingRepo, IApartmentRepo apartmentRepo, IUserRepo userRepo,
            IUnitOfWork unitOfWork)
        {
            _bookingRepo = bookingRepo;
            _apartmentRepo = apartmentRepo;
            _userRepo = userRepo;
            _unitOfWork = unitOfWork;
        }


        public async Task CreateBookingAsync(int userId, CreateBookingRequest request)
        {
            ValidateCreateRequest(request);

            User? user = await _userRepo.GetUserByIdAsync(userId);
            if (user == null)
                throw new NotFoundException("User Not Found");
            ValidateUserToBook(user);

            Apartment? apartment = await  _apartmentRepo.GetByIdAsync(request.ApartmentId!.Value);
            if (apartment == null)
                throw new NotFoundException("Apartment Not Found");
            ValidateApartmentToBook(apartment!);
            await CheckApartmentAvailablityInDateAsync(apartment!.ApartmentId, request.StartDate!.Value, request.EndDate!.Value);

            Booking booking = CreateBookingObject(userId, apartment.PricePerNight, request);

            await _bookingRepo.AddBookingAsync(booking);
        }

        public async Task CancelBookingAsync(int userId, int bookingId)
        {
            Booking? booking = await _bookingRepo.GetByIdAsync(bookingId);
            if (booking == null)
                throw new NotFoundException("Booking Not Found");
            if (booking.TenantId != userId)
                throw new ForbiddenException("Can Cancel Your Booking Only");
            ValidateBookingToCancel(booking);

            User? user = await _userRepo.GetUserByIdAsync(userId);
            if (user == null)
                throw new NotFoundException("User Not Found");
            ValidateUserToCancelBook(user);
            ChangeBookingStatus(booking, BookingStatus.Cancelled);

            await _unitOfWork.BeginTransactionAsync();

            try
            {
                await _bookingRepo.UpdateBookingAsync(booking);
                await _bookingRepo.RejectPendingModificationRequestsAsync(booking.BookingId);
                await _unitOfWork.CommitTransactionAsync();
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        public async Task<(List<TenantBookingHistoryItem> Items, int Count)> GetTenantHistoryAsync(
            int tenantId,
            TenantBookingHistoryParams filterParams)
        {
            User? user = await _userRepo.GetUserByIdAsync(tenantId);
            if (user == null)
                throw new NotFoundException("User Not Found");

            ValidateTenantForHistory(user);

            return await _bookingRepo.GetTenantHistoryWithCountAsync(tenantId, filterParams);
        }

        public async Task CreateBookingModificationRequestAsync(int userId, int bookingId, CreateBookingModificationRequest request)
        {
            ValidateCreateBookingModificationRequest(request);

            User? user = await _userRepo.GetUserByIdAsync(userId);
            if (user == null)
                throw new NotFoundException("User Not Found");
            ValidateUserToModifyBooking(user);

            Booking? booking = await _bookingRepo.GetByIdAsync(bookingId);
            if (booking == null)
                throw new NotFoundException("Booking Not Found");
            ValidateBookingOwnership(booking, userId);
            ValidateBookingApproved(booking);
            ValidateDatesAreNotSame(booking, request.NewStartDate!.Value, request.NewEndDate!.Value);

            await CheckNoPendingModificationRequestAsync(bookingId);

            Apartment? apartment = await _apartmentRepo.GetByIdAsync(booking.ApartmentId);
            if (apartment == null)
                throw new NotFoundException("Apartment Not Found");
            ValidateApartmentToModify(apartment);

            await CheckNoOverlappingApprovedBookingAsync(
                booking.ApartmentId,
                bookingId,
                request.NewStartDate!.Value,
                request.NewEndDate!.Value);

            BookingModificationRequest modificationRequest = CreateBookingModificationRequestObject(
                booking,
                apartment.PricePerNight,
                request);

            await _bookingRepo.AddBookingModificationRequestAsync(modificationRequest);
        }

        public async Task<(List<OwnerBookingRequestItem> Items, int Count)> GetOwnerRequestsAsync(
            int ownerId,
            OwnerBookingRequestParams filterParams)
        {
            User? owner = await _userRepo.GetUserByIdAsync(ownerId);
            if (owner == null)
                throw new NotFoundException("User Not Found");

            ValidateOwnerForBookingRequests(owner);

            return await _bookingRepo.GetOwnerRequestsWithCountAsync(ownerId, filterParams);
        }

        public async Task<(List<OwnerModificationRequestItem> Items, int Count)> GetOwnerModificationRequestsAsync(
            int ownerId,
            OwnerModificationRequestParams filterParams)
        {
            User? owner = await _userRepo.GetUserByIdAsync(ownerId);
            if (owner == null)
                throw new NotFoundException("User Not Found");

            ValidateOwnerForBookingRequests(owner);

            return await _bookingRepo.GetOwnerModificationRequestsWithCountAsync(ownerId, filterParams);
        }

        public async Task RejectBookingAsync(int bookingId, int ownerId)
        {
            User? owner = await _userRepo.GetUserByIdAsync(ownerId);
            if (owner == null)
                throw new NotFoundException("User Not Found");
            ValidateOwnerForBookingRequests(owner);

            Booking? booking = await _bookingRepo.GetByIdAsync(bookingId);
            if (booking == null)
                throw new NotFoundException("Booking Not Found");

            Apartment? apartment = await _apartmentRepo.GetByIdAsync(booking.ApartmentId);
            if (apartment == null)
                throw new NotFoundException("Apartment Not Found");

            ValidateBookingOwnershipByOwner(booking, apartment, ownerId);
            ValidateBookingToReject(booking);

            ChangeBookingStatus(booking, BookingStatus.Rejected);
            await _bookingRepo.UpdateBookingAsync(booking);
        }

        public async Task RejectBookingModificationRequestAsync(int requestId, int ownerId)
        {
            User? owner = await _userRepo.GetUserByIdAsync(ownerId);
            if (owner == null)
                throw new NotFoundException("User Not Found");
            ValidateOwnerForBookingRequests(owner);

            BookingModificationRequest? request = await _bookingRepo.GetModificationRequestByIdAsync(requestId);
            if (request == null)
                throw new NotFoundException("Booking Modification Request Not Found");

            ValidateModificationRequestOwnership(request, ownerId);
            ValidateModificationRequestToReject(request);

            ChangeModificationRequestStatus(
                request,
                BookingModificationRequestStatus.Rejected);
            await _bookingRepo.UpdateBookingModificationRequestAsync(request);
        }

        public async Task ApproveBookingAsync(int bookingId, int ownerId)
        {
            User? owner = await _userRepo.GetUserByIdAsync(ownerId);
            if (owner == null)
                throw new NotFoundException("User Not Found");
            ValidateOwnerForBookingRequests(owner);

            Booking? booking = await _bookingRepo.GetByIdAsync(bookingId);
            if (booking == null)
                throw new NotFoundException("Booking Not Found");

            Apartment? apartment = await _apartmentRepo.GetByIdAsync(booking.ApartmentId);
            if (apartment == null)
                throw new NotFoundException("Apartment Not Found");

            ValidateBookingOwnershipByOwner(booking, apartment, ownerId);
            ValidateApartmentToApprove(apartment);
            ValidateBookingToApprove(booking);

            if (await _bookingRepo.IsApprovedApartmentBookingInDateExcludingBookingAsync(
                booking.ApartmentId,
                booking.BookingId,
                booking.StartDate,
                booking.EndDate))
                throw new ConflictException("Apartment Is Already Booked In This Date");

            ChangeBookingStatus(booking, BookingStatus.Approved);

            await _unitOfWork.BeginTransactionAsync();

            try
            {
                await _bookingRepo.UpdateBookingAsync(booking);

                await _bookingRepo.RejectPendingOverlappingBookingsAsync(
                    booking.ApartmentId,
                    booking.BookingId,
                    booking.StartDate,
                    booking.EndDate);

                await _bookingRepo.RejectPendingOverlappingModificationRequestsAsync(
                    booking.ApartmentId,
                    booking.StartDate,
                    booking.EndDate);

                await _unitOfWork.CommitTransactionAsync();
            }
            catch
            { 
                await _unitOfWork.RollbackTransactionAsync();

                throw;
            }
        }

        public async Task ApproveBookingModificationRequestAsync(int requestId, int ownerId)
        {
            User? owner = await _userRepo.GetUserByIdAsync(ownerId);
            if (owner == null)
                throw new NotFoundException("User Not Found");
            ValidateOwnerForBookingRequests(owner);

            BookingModificationRequest? request = await _bookingRepo.GetModificationRequestByIdAsync(requestId);
            if (request == null)
                throw new NotFoundException("Booking Modification Request Not Found");

            ValidateModificationRequestOwnership(request, ownerId);
            ValidateModificationRequestToApprove(request);
            ValidateApartmentToApprove(request.Booking.Apartment);

            if (await _bookingRepo.IsApprovedApartmentBookingInDateExcludingBookingAsync(
                request.Booking.ApartmentId,
                request.BookingId,
                request.NewStartDate,
                request.NewEndDate))
                throw new ConflictException("Apartment Is Already Booked In This Date");

            Booking booking = request.Booking;
            booking.StartDate = request.NewStartDate;
            booking.EndDate = request.NewEndDate;
            booking.TotalPrice = request.NewTotalPrice;
            ChangeBookingStatus(booking, BookingStatus.Approved);
            ChangeModificationRequestStatus(
                request,
                BookingModificationRequestStatus.Approved);

            await _unitOfWork.BeginTransactionAsync();

            try
            {
                await _bookingRepo.UpdateBookingAsync(booking);
                await _bookingRepo.UpdateBookingModificationRequestAsync(request);

                await _bookingRepo.RejectPendingOverlappingBookingsAsync(
                    booking.ApartmentId,
                    booking.BookingId,
                    booking.StartDate,
                    booking.EndDate);

                await _bookingRepo.RejectPendingOverlappingModificationRequestsAsync(
                    booking.ApartmentId,
                    booking.StartDate,
                    booking.EndDate);

                await _unitOfWork.CommitTransactionAsync();
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        public Task CompleteApprovedBookingsAsync()
        {
            return CompleteApprovedBookingsAsync(DateOnly.FromDateTime(DateTime.UtcNow));
        }

        public Task CompleteApprovedBookingsAsync(DateOnly currentDate)
        {
            return _bookingRepo.CompleteApprovedBookingsAsync(currentDate);
        }

        public Task RejectOldPendingBookingsAsync()
        {
            return RejectOldPendingBookingsAsync(DateOnly.FromDateTime(DateTime.UtcNow));
        }

        public Task RejectOldPendingBookingsAsync(DateOnly currentDate)
        {
            return _bookingRepo.RejectOldPendingBookingsAsync(currentDate);
        }

        public Task RejectOldPendingModificationRequestsAsync()
        {
            return RejectOldPendingModificationRequestsAsync(DateOnly.FromDateTime(DateTime.UtcNow));
        }

        public Task RejectOldPendingModificationRequestsAsync(DateOnly currentDate)
        {
            return _bookingRepo.RejectOldPendingModificationRequestsAsync(currentDate);
        }

        public Task RejectModificationRequestsForStartedBookingsAsync()
        {
            return RejectModificationRequestsForStartedBookingsAsync(DateOnly.FromDateTime(DateTime.UtcNow));
        }

        public Task RejectModificationRequestsForStartedBookingsAsync(DateOnly currentDate)
        {
            return _bookingRepo.RejectModificationRequestsForStartedBookingsAsync(currentDate);
        }

        static private void ChangeBookingStatus(Booking booking, BookingStatus status)
        {
            booking.Status = status;
            booking.UpdatedAt = DateTime.UtcNow;
        }
        static private void ChangeModificationRequestStatus(BookingModificationRequest request, BookingModificationRequestStatus status)
        {
            request.Status = status;
        }
        static private void ValidateBookingToCancel(Booking booking)
        {
            if (booking.Status != BookingStatus.Pending && booking.Status != BookingStatus.Approved)
                throw new InvalidOperationException("Can Cancel Only Approved/Pending Booking");
            if (booking.StartDate <= DateOnly.FromDateTime(DateTime.UtcNow))
                throw new InvalidOperationException("Cant Cancel Old/Currecnt Booking");
        }
        static private Booking CreateBookingObject(int userId, decimal apartmentPricePerNight, CreateBookingRequest request)
        {
            Booking booking = new Booking();
            DateTime currentDateTime = DateTime.UtcNow;

            booking.TenantId = userId;
            booking.ApartmentId = request.ApartmentId!.Value;
            booking.StartDate = request.StartDate!.Value;
            booking.EndDate = request.EndDate!.Value;
            booking.Status = BookingStatus.Pending;
            booking.TotalPrice = apartmentPricePerNight * (booking.EndDate.DayNumber - booking.StartDate.DayNumber);
            booking.CreatedAt = currentDateTime;
            booking.UpdatedAt = currentDateTime;

            return booking;
        }
        
        static private void ValidateCreateRequest(CreateBookingRequest request)
        {
            if (request.StartDate is null || request.StartDate <= DateOnly.FromDateTime(DateTime.UtcNow))
                throw new InvalidOperationException("Start Date Should be In Future");
            if (request.EndDate is null || request.EndDate <= request.StartDate)
                throw new InvalidOperationException("End Date Should Be Greater/Equal Start Date");
        }
        
        static private void ValidateApartmentToBook(Apartment apartment)
        {
            if (apartment.DeletedAt is not null)
                throw new NotFoundException("Apartment Not Found");

            if (!apartment.IsActive)
                throw new InvalidOperationException("Apartment Not Active");
        }
        
        private async Task CheckApartmentAvailablityInDateAsync(int apartmentId, DateOnly startDate, DateOnly endDate)
        {
            if (await _bookingRepo.IsApprovedApartmentBookingInDateAsync(apartmentId, startDate, endDate))
                throw new ConflictException("Apartment Booked In This Date");
        }
        
        static private void ValidateUserToBook(User user)
        {
            if (user.DeletedAt is not null)
                throw new NotFoundException("User Not Found");
            if (user.Status != UserStatus.Approved)
                throw new ForbiddenException("Only Approved User Can Book");
            if (user.Role != UserRoles.Tenant)
                throw new ForbiddenException("Only Tenant Can Book");
        }
        static private void ValidateUserToCancelBook(User user)
        {
            if (user.DeletedAt is not null)
                throw new NotFoundException("User Not Found");
            if (user.Status != UserStatus.Approved)
                throw new ForbiddenException("Only Approved User Can Cancel");
        }
        static private void ValidateTenantForHistory(User user)
        {
            if (user.DeletedAt is not null)
                throw new NotFoundException("User Not Found");
            if (user.Status != UserStatus.Approved)
                throw new ForbiddenException("Only Approved User Can View Booking History");
            if (user.Role != UserRoles.Tenant)
                throw new ForbiddenException("Only Tenant Can View Booking History");
        }
        static private void ValidateUserToModifyBooking(User user)
        {
            if (user.DeletedAt is not null)
                throw new NotFoundException("User Not Found");
            if (user.Status != UserStatus.Approved)
                throw new ForbiddenException("Only Approved User Can Modify Booking");
            if (user.Role != UserRoles.Tenant)
                throw new ForbiddenException("Only Tenant Can Modify Booking");
        }
        static private void ValidateBookingOwnership(Booking booking, int userId)
        {
            if (booking.TenantId != userId)
                throw new ForbiddenException("This is not your booking");
        }
        static private void ValidateBookingOwnershipByOwner(Booking booking, Apartment apartment, int ownerId)
        {
            if(booking.ApartmentId != apartment.ApartmentId)
                throw new ForbiddenException("This is not your apartment booking");

            if (apartment.OwnerId != ownerId)
                throw new ForbiddenException("This is not your apartment booking");
        }
        static private void ValidateBookingApproved(Booking booking)
        {
            if (booking.Status != BookingStatus.Approved)
                throw new InvalidOperationException("Only Approved Booking Can Be Modified");
        }
        static private void ValidateDatesAreNotSame(Booking booking, DateOnly newStartDate, DateOnly newEndDate)
        {
            if (booking.StartDate == newStartDate && booking.EndDate == newEndDate)
                throw new InvalidOperationException("New dates should be different from the current dates");
        }
        private async Task CheckNoPendingModificationRequestAsync(int bookingId)
        {
            if (await _bookingRepo.HasPendingModificationRequestAsync(bookingId))
                throw new ConflictException("There is a pending modification request for this booking");
        }
        static private void ValidateApartmentToModify(Apartment apartment)
        {
            if (apartment.DeletedAt is not null)
                throw new NotFoundException("Apartment Not Found");

            if (!apartment.IsActive)
                throw new InvalidOperationException("Apartment Not Active");
        }
        private async Task CheckNoOverlappingApprovedBookingAsync(int apartmentId, int currentBookingId, DateOnly newStartDate, DateOnly newEndDate)
        {
            if (await _bookingRepo.IsApprovedApartmentBookingInDateExcludingBookingAsync(apartmentId, currentBookingId, newStartDate, newEndDate))
                throw new ConflictException("This modification request overlaps with an existing approved booking");
        }
        static private BookingModificationRequest CreateBookingModificationRequestObject(Booking booking, decimal apartmentPricePerNight, CreateBookingModificationRequest request)
        {
            DateOnly newStartDate = request.NewStartDate!.Value;
            DateOnly newEndDate = request.NewEndDate!.Value;

            return new BookingModificationRequest
            {
                BookingId = booking.BookingId,
                NewStartDate = newStartDate,
                NewEndDate = newEndDate,
                NewTotalPrice = apartmentPricePerNight * (newEndDate.DayNumber - newStartDate.DayNumber),
                Status = BookingModificationRequestStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };
        }
        static private void ValidateCreateBookingModificationRequest(CreateBookingModificationRequest request)
        {
            if (request.NewStartDate is null || request.NewStartDate <= DateOnly.FromDateTime(DateTime.UtcNow))
                throw new InvalidOperationException("New Start Date Should be In Future");
            if (request.NewEndDate is null || request.NewEndDate <= request.NewStartDate)
                throw new InvalidOperationException("New End Date Should Be Greater/Equal New Start Date");
        }
        static private void ValidateOwnerForBookingRequests(User owner)
        {
            if (owner.DeletedAt is not null)
                throw new NotFoundException("User Not Found");
            if (owner.Status != UserStatus.Approved)
                throw new ForbiddenException("Only Approved User Can View Booking Requests");
            if (owner.Role != UserRoles.Owner)
                throw new ForbiddenException("Only Owner Can View Booking Requests");
        }
        static private void ValidateBookingToReject(Booking booking)
        {
            if (booking.Status != BookingStatus.Pending)
                throw new ConflictException("Only Pending Booking Can Be Rejected");
        }
        static private void ValidateModificationRequestOwnership(BookingModificationRequest request, int ownerId)
        {
            if (request.Booking.Apartment.OwnerId != ownerId)
                throw new ForbiddenException("This is not your apartment booking modification request");
        }
        static private void ValidateModificationRequestToReject(BookingModificationRequest request)
        {
            if (request.Status != BookingModificationRequestStatus.Pending)
                throw new ConflictException("Only Pending Booking Modification Request Can Be Rejected");
        }
        static private void ValidateBookingToApprove(Booking booking)
        {
            if (booking.Status != BookingStatus.Pending)
                throw new ConflictException("Only Pending Booking Can Be Approved");
            if (booking.StartDate <= DateOnly.FromDateTime(DateTime.UtcNow))
                throw new InvalidOperationException("Cannot Approve A Past Or Current Booking");
            if (booking.EndDate <= booking.StartDate)
                throw new InvalidOperationException("Booking End Date Must Be After Start Date");
        }
        static private void ValidateApartmentToApprove(Apartment apartment)
        {
            if (apartment.DeletedAt is not null)
                throw new NotFoundException("Apartment Not Found");
            if (!apartment.IsActive)
                throw new InvalidOperationException("Apartment Not Active");
        }
        static private void ValidateModificationRequestToApprove(BookingModificationRequest request)
        {
            if (request.Status != BookingModificationRequestStatus.Pending)
                throw new ConflictException("Only Pending Booking Modification Request Can Be Approved");
            if (request.Booking.Status != BookingStatus.Approved)
                throw new ConflictException("Booking Must Still Be Approved Before Its Modification Can Be Approved");
            if (request.NewStartDate <= DateOnly.FromDateTime(DateTime.UtcNow))
                throw new InvalidOperationException("Cannot Approve A Modification For A Past Or Current Date");
            if (request.NewEndDate <= request.NewStartDate)
                throw new InvalidOperationException("Modification End Date Must Be After Start Date");
        }
    }
}
