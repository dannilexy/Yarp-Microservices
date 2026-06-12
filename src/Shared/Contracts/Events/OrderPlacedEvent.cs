namespace Contracts.Events;

/// <summary>
/// Published by OrderService when a customer successfully places an order.
/// Consumed by ProductService (reserve stock) and UserService (update order history).
/// </summary>
public record OrderPlacedEvent(
    Guid OrderId,
    Guid CustomerId,
    IReadOnlyList<OrderLineItem> Lines,
    decimal TotalAmount,
    DateTimeOffset PlacedAt);

public record OrderLineItem(
    Guid ProductId,
    int Quantity,
    decimal UnitPrice);
