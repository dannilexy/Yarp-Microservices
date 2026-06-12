namespace UserService.Api.Models;

public class User
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public List<UserOrderSummary> OrderHistory { get; set; } = [];
}

/// <summary>
/// Denormalised snapshot of an order stored in the user's own DB.
/// Populated by consuming OrderPlacedEvent — avoids cross-service joins.
/// </summary>
public class UserOrderSummary
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid OrderId { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTimeOffset PlacedAt { get; set; }
    public User User { get; set; } = null!;
}
