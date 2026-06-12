using MassTransit;
using Microsoft.EntityFrameworkCore;
using ProductService.Api.Consumers;
using ProductService.Api.Data;

var builder = WebApplication.CreateBuilder(args);

// ── Database ─────────────────────────────────────────────────────────────
builder.Services.AddDbContext<ProductDbContext>(opts =>
    opts.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// ── MassTransit / RabbitMQ ────────────────────────────────────────────────
builder.Services.AddMassTransit(x =>
{
    // Register the consumer — MassTransit auto-creates:
    //   Exchange: "Contracts.Events:OrderPlacedEvent"
    //   Queue:    "product-service"
    x.AddConsumer<OrderPlacedConsumer>();

    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host(builder.Configuration["RabbitMq:Host"], "/", h =>
        {
            h.Username(builder.Configuration["RabbitMq:Username"]!);
            h.Password(builder.Configuration["RabbitMq:Password"]!);
        });

        cfg.ConfigureEndpoints(ctx);
    });
});

// ── API ───────────────────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ── Health Checks ─────────────────────────────────────────────────────────
builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("Default")!,
               name: "products-db",
               tags: ["db", "postgres"]);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ProductDbContext>();
    await db.Database.MigrateAsync();
}

app.UseSwagger();

if (app.Environment.IsDevelopment())
    app.UseSwaggerUI();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
