using API.Common;
using BLL.Interfaces;
using Contracts.DTOs;
using Contracts.DTOs.booking;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [Route("api/bookings")]
    [ApiController]
    [Tags("Bookings")]
    public class BookingController : ControllerBase
    {
        private readonly IBookingService _bookingService;

        public BookingController(IBookingService bookingService)
        {
            _bookingService = bookingService;
        }

        /// <summary>Gets a tenant's paginated booking history.</summary>
        /// <param name="filterParams">Pagination and booking filtering options.</param>
        /// <response code="200">A paginated booking history was returned.</response>
        /// <response code="400">The query parameters are invalid.</response>
        [HttpGet("tenant/history")]
        [ProducesResponseType(typeof(ApiResponse<PagedResponse<TenantBookingHistoryItem>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<ApiResponse<PagedResponse<TenantBookingHistoryItem>>>> GetTenantHistory(
            [FromQuery] TenantBookingHistoryParams filterParams)
        {
            int tenantId = 7; // TEST!! : Need to be deleted

            (List<TenantBookingHistoryItem> Items, int Count) items_total =
                await _bookingService.GetTenantHistoryAsync(tenantId, filterParams);

            var response = new PagedResponse<TenantBookingHistoryItem>
            {
                Items = items_total.Items,
                TotalCount = items_total.Count,
                Page = filterParams.Page,
                PageSize = filterParams.PageSize
            };

            return Ok(response);
        }

        /// <summary>Creates a booking for the tenant.</summary>
        /// <param name="createRequest">The booking details.</param>
        /// <response code="204">The booking was created successfully.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="404">The apartment or tenant was not found.</response>
        /// <response code="409">The apartment is unavailable for the requested dates.</response>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        public async Task<ActionResult> CreateBooking([FromBody] CreateBookingRequest createRequest)
        {
            int userId = 7; // TEST!! : Need to be deleted

            await _bookingService.CreateBookingAsync(userId, createRequest);

            return NoContent();
        }

        /// <summary>Cancels a booking owned by the tenant.</summary>
        /// <param name="bookingId">The ID of the booking to cancel.</param>
        /// <response code="204">The booking was cancelled successfully.</response>
        /// <response code="403">The tenant cannot cancel this booking.</response>
        /// <response code="404">The booking was not found.</response>
        /// <response code="409">The booking cannot be cancelled in its current state.</response>
        [HttpPatch("{bookingId:int}/cancel")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        public async Task<ActionResult> CancelBooking([FromRoute] int bookingId)
        {
            int userId = 7;

            await _bookingService.CancelBookingAsync(userId, bookingId);

            return NoContent();
        }

        /// <summary>Creates a modification request for an approved booking.</summary>
        /// <param name="bookingId">The ID of the booking to modify.</param>
        /// <param name="request">The requested new booking dates.</param>
        /// <response code="204">The modification request was created successfully.</response>
        /// <response code="403">The user does not own the booking or is not allowed to modify it.</response>
        /// <response code="404">The user, booking, or apartment was not found.</response>
        /// <response code="409">The booking dates overlap or already have a pending modification request.</response>
        [HttpPost("{bookingId:int}/modification-request")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        public async Task<ActionResult> CreateBookingModificationRequest(
            [FromRoute] int bookingId,
            [FromBody] CreateBookingModificationRequest request)
        {
            int userId = 7; // TEST!! : Need to be deleted

            await _bookingService.CreateBookingModificationRequestAsync(userId, bookingId, request);

            return NoContent();
        }

        /// <summary>Gets paginated booking requests for the owner's apartments.</summary>
        /// <param name="filterParams">Pagination and booking status filtering options.</param>
        /// <response code="200">A paginated list of booking requests was returned.</response>
        /// <response code="400">The query parameters are invalid.</response>
        /// <response code="403">The user is not an approved owner.</response>
        /// <response code="404">The owner was not found.</response>
        [HttpGet("owner/requests")]
        [ProducesResponseType(typeof(ApiResponse<PagedResponse<OwnerBookingRequestItem>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<PagedResponse<OwnerBookingRequestItem>>> GetOwnerRequests(
            [FromQuery] OwnerBookingRequestParams filterParams)
        {
            int ownerId = 2; // TEST!! : Need to be deleted

            (List<OwnerBookingRequestItem> Items, int Count) items_total =
                await _bookingService.GetOwnerRequestsAsync(ownerId, filterParams);

            var response = new PagedResponse<OwnerBookingRequestItem>
            {
                Items = items_total.Items,
                TotalCount = items_total.Count,
                Page = filterParams.Page,
                PageSize = filterParams.PageSize
            };

            return Ok(response);
        }

        /// <summary>Gets paginated pending modification requests for the owner's approved bookings.</summary>
        /// <param name="filterParams">Pagination options.</param>
        /// <response code="200">A paginated list of pending modification requests was returned.</response>
        /// <response code="400">The query parameters are invalid.</response>
        /// <response code="403">The user is not an approved owner.</response>
        /// <response code="404">The owner was not found.</response>
        [HttpGet("owner/modification-requests")]
        [ProducesResponseType(typeof(ApiResponse<PagedResponse<OwnerModificationRequestItem>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<PagedResponse<OwnerModificationRequestItem>>> GetOwnerModificationRequests(
            [FromQuery] OwnerModificationRequestParams filterParams)
        {
            int ownerId = 2; // TEST!! : Need to be deleted

            (List<OwnerModificationRequestItem> Items, int Count) items_total =
                await _bookingService.GetOwnerModificationRequestsAsync(ownerId, filterParams);

            var response = new PagedResponse<OwnerModificationRequestItem>
            {
                Items = items_total.Items,
                TotalCount = items_total.Count,
                Page = filterParams.Page,
                PageSize = filterParams.PageSize
            };

            return Ok(response);
        }

        /// <summary>Rejects a pending booking request for the owner's apartment.</summary>
        /// <param name="bookingId">The ID of the booking to reject.</param>
        /// <response code="204">The booking was rejected successfully.</response>
        /// <response code="403">The user is not an approved owner of the apartment.</response>
        /// <response code="404">The owner, booking, or apartment was not found.</response>
        /// <response code="409">The booking cannot be rejected in its current state.</response>
        [HttpPatch("{bookingId:int}/reject")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        public async Task<ActionResult> RejectBooking([FromRoute] int bookingId)
        {
            int ownerId = 2; // TEST!! : Need to be deleted

            await _bookingService.RejectBookingAsync(bookingId, ownerId);

            return NoContent();
        }

        /// <summary>Rejects a pending booking modification request for the owner's apartment.</summary>
        /// <param name="requestId">The ID of the modification request to reject.</param>
        /// <response code="204">The modification request was rejected successfully.</response>
        /// <response code="403">The user is not an approved owner of the apartment.</response>
        /// <response code="404">The owner or modification request was not found.</response>
        /// <response code="409">The modification request cannot be rejected in its current state.</response>
        [HttpPatch("modification-requests/{requestId:int}/reject")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        public async Task<ActionResult> RejectBookingModificationRequest([FromRoute] int requestId)
        {
            int ownerId = 2; // TEST!! : Need to be deleted

            await _bookingService.RejectBookingModificationRequestAsync(requestId, ownerId);

            return NoContent();
        }

        /// <summary>Approves a pending booking request for the owner's apartment.</summary>
        /// <param name="bookingId">The ID of the booking to approve.</param>
        /// <response code="204">The booking was approved successfully.</response>
        /// <response code="403">The user is not an approved owner of the apartment.</response>
        /// <response code="404">The owner, booking, or apartment was not found.</response>
        /// <response code="409">The booking cannot be approved or conflicts with an existing approved booking.</response>
        [HttpPatch("{bookingId:int}/approve")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        public async Task<ActionResult> ApproveBooking([FromRoute] int bookingId)
        {
            int ownerId = 2; // TEST!! : Need to be deleted

            await _bookingService.ApproveBookingAsync(bookingId, ownerId);

            return NoContent();
        }

        /// <summary>Approves a pending booking modification request for the owner's apartment.</summary>
        /// <param name="requestId">The ID of the modification request to approve.</param>
        /// <response code="204">The modification request was approved successfully.</response>
        /// <response code="403">The user is not an approved owner of the apartment.</response>
        /// <response code="404">The owner or modification request was not found.</response>
        /// <response code="409">The modification request cannot be approved or conflicts with an existing approved booking.</response>
        [HttpPatch("modification-requests/{requestId:int}/approve")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        public async Task<ActionResult> ApproveBookingModificationRequest([FromRoute] int requestId)
        {
            int ownerId = 2; // TEST!! : Need to be deleted

            await _bookingService.ApproveBookingModificationRequestAsync(requestId, ownerId);

            return NoContent();
        }
    }
}
