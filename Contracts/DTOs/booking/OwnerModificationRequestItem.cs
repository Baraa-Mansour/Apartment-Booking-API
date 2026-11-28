using Contracts.Enums;

namespace Contracts.DTOs.booking
{
    public class OwnerModificationRequestItem
    {
        public int RequestId { get; set; }
        public int BookingId { get; set; }
        public int ApartmentId { get; set; }
        public string ApartmentTitle { get; set; } = null!;
        public int TenantId { get; set; }
        public string TenantName { get; set; } = null!;
        public string TenantPhone { get; set; } = null!;
        public DateOnly CurrentStartDate { get; set; }
        public DateOnly CurrentEndDate { get; set; }
        public decimal CurrentTotalPrice { get; set; }
        public DateOnly NewStartDate { get; set; }
        public DateOnly NewEndDate { get; set; }
        public decimal NewTotalPrice { get; set; }
        public BookingModificationRequestStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? CoverImageUrl { get; set; }
    }
}
