using Contracts.Events;
using MassTransit;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderService.Api.Data;
using OrderService.Api.Models;

namespace OrderService.Api.Controllers;

[ApiController]
[Route("orders")]
public class OrdersController(
    OrderDbContext db,
    IPublishEndpoint publishEndpoint,
    ILogger<OrdersController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var orders = await db.Orders
            .Include(o => o.Lines)
            .AsNoTracking()
            .ToListAsync();
        return Ok(orders);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var order = await db.Orders
            .Include(o => o.Lines)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id);

        return order is null ? NotFound() : Ok(order);
    }

    [HttpPost]
    public async Task<IActionResult> PlaceOrder([FromBody] PlaceOrderRequest request)
    {
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = request.CustomerId,
            Status = OrderStatus.Pending,
            PlacedAt = DateTimeOffset.UtcNow,
            Lines = request.Lines.Select(l => new OrderLine
            {
                Id = Guid.NewGuid(),
                ProductId = l.ProductId,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice
            }).ToList()
        };
        order.TotalAmount = order.Lines.Sum(l => l.Quantity * l.UnitPrice);

        db.Orders.Add(order);
        await db.SaveChangesAsync();

        // Publish domain event — downstream services react asynchronously
        await publishEndpoint.Publish(new OrderPlacedEvent(
            OrderId: order.Id,
            CustomerId: order.CustomerId,
            Lines: order.Lines.Select(l => new OrderLineItem(l.ProductId, l.Quantity, l.UnitPrice)).ToList(),
            TotalAmount: order.TotalAmount,
            PlacedAt: order.PlacedAt));

        logger.LogInformation("Order {OrderId} placed and event published", order.Id);

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, new { order.Id });
    }
}

public record PlaceOrderRequest(
    Guid CustomerId,
    List<PlaceOrderLine> Lines);

public record PlaceOrderLine(
    Guid ProductId,
    int Quantity,
    decimal UnitPrice);
