using Contracts.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using UserService.Api.Data;
using UserService.Api.Models;

namespace UserService.Api.Consumers;

/// <summary>
/// Reacts to OrderPlacedEvent by appending a summary to the customer's order history.
/// This is the denormalisation pattern: User Service owns its own read model.
/// </summary>
public class OrderPlacedConsumer(
    UserDbContext db,
    ILogger<OrderPlacedConsumer> logger) : IConsumer<OrderPlacedEvent>
{
    public async Task Consume(ConsumeContext<OrderPlacedEvent> context)
    {
        var evt = context.Message;

        var userExists = await db.Users.AnyAsync(u => u.Id == evt.CustomerId);
        if (!userExists)
        {
            logger.LogWarning(
                "No user found with id {CustomerId} for order {OrderId} — skipping history update",
                evt.CustomerId, evt.OrderId);
            return;
        }

        db.OrderHistory.Add(new UserOrderSummary
        {
            Id = Guid.NewGuid(),
            UserId = evt.CustomerId,
            OrderId = evt.OrderId,
            TotalAmount = evt.TotalAmount,
            PlacedAt = evt.PlacedAt
        });

        await db.SaveChangesAsync();

        logger.LogInformation(
            "Order history updated for customer {CustomerId}, order {OrderId}",
            evt.CustomerId, evt.OrderId);
    }
}
