namespace DuanNet.Models;

public class StaffUser
{
    public int StaffUserId { get; set; }
    public string UserName { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "Staff";
    public string ApprovalStatus { get; set; } = "Approved";
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PasswordResetToken
{
    public int PasswordResetTokenId { get; set; }
    public int StaffUserId { get; set; }
    public string TokenHash { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
    public int AttemptCount { get; set; }
}

public class Category
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<Product> Products { get; set; } = new List<Product>();
}

public class Product
{
    public int ProductId { get; set; }
    public int CategoryId { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsAvailable { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public Category Category { get; set; } = null!;
}

public class SalesOrder
{
    public int OrderId { get; set; }
    public string OrderCode { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string? Note { get; set; }
    public string? CancellationReason { get; set; }
    public int? CancelledByStaffUserId { get; set; }
    public DateTime? CancelledAt { get; set; }
    public StaffUser? CancelledByStaffUser { get; set; }
    public string Status { get; set; } = "Pending";
    public decimal Total { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int? StaffUserId { get; set; }
    public StaffUser? StaffUser { get; set; }
    public int? ShiftId { get; set; }
    public SalesShift? Shift { get; set; }
    public string FulfillmentType { get; set; } = "Pickup";
    public string? DeliveryAddress { get; set; }
    public string? City { get; set; }
    public int? TableNumber { get; set; }
    public string PaymentMethod { get; set; } = "Cash";
    public string PaymentStatus { get; set; } = "Unpaid";
    public string? TransferMemo { get; set; }
    public string? ShippingProvider { get; set; }
    public string? TrackingNumber { get; set; }
    public decimal? ShippingFee { get; set; }
    public DeliveryStatus? DeliveryStatus { get; set; }
    public string? ShippingFailureReason { get; set; }
    public DateTime? ShippingCreationStartedAt { get; set; }
    public ICollection<SalesOrderItem> Items { get; set; } = new List<SalesOrderItem>();
}

public class SalesOrderItem
{
    public int OrderItemId { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
    public SalesOrder Order { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

public class SalesShift
{
    public int ShiftId { get; set; }
    public int StaffUserId { get; set; }
    public DateTime StartedAt { get; set; }
    public decimal OpeningCash { get; set; }
    public decimal? ExpectedCashAtClose { get; set; }
    public decimal? CountedCash { get; set; }
    public DateTime? ClosedAt { get; set; }
    public string? ClosingNote { get; set; }
    public StaffUser StaffUser { get; set; } = null!;
}
