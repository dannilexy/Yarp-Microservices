using Contracts.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using ProductService.Api.Data;

namespace ProductService.Api.Consumers;

/// <summary>
/// Reacts to OrderPlacedEvent by decrementing stock for each ordered product.
/// If stock is insufficient, the line is skipped and logged — compensation logic
/// (e.g. cancelling the order) would be handled via a saga in a real system.
/// </summary>
public class OrderPlacedConsumer(
    ProductDbContext db,
    ILogger<OrderPlacedConsumer> logger) : IConsumer<OrderPlacedEvent>
{
    public async Task Consume(ConsumeContext<OrderPlacedEvent> context)
    {
        var evt = context.Message;
        logger.LogInformation(
            "Received OrderPlacedEvent for order {OrderId} with {LineCount} line(s)",
            evt.OrderId, evt.Lines.Count);

        foreach (var line in evt.Lines)
        {
            var product = await db.Products.FirstOrDefaultAsync(p => p.Id == line.ProductId);
            if (product is null)
            {
                logger.LogWarning("Product {ProductId} not found — skipping stock reservation", line.ProductId);
                continue;
            }

            if (product.StockQuantity < line.Quantity)
            {
                logger.LogWarning(
                    "Insufficient stock for product {ProductId}: requested {Requested}, available {Available}",
                    line.ProductId, line.Quantity, product.StockQuantity);
                continue;
            }

            product.StockQuantity -= line.Quantity;
            product.UpdatedAt = DateTimeOffset.UtcNow;
            logger.LogInformation(
                "Reserved {Qty} unit(s) of product {ProductId}, remaining stock: {Stock}",
                line.Quantity, line.ProductId, product.StockQuantity);
        }

        await db.SaveChangesAsync();
    }
}
