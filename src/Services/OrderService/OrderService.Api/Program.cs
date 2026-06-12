using MassTransit;
using Microsoft.EntityFrameworkCore;
using OrderService.Api.Data;

var builder = WebApplication.CreateBuilder(args);

// ── Database ─────────────────────────────────────────────────────────────
builder.Services.AddDbContext<OrderDbContext>(opts =>
    opts.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// ── MassTransit / RabbitMQ ────────────────────────────────────────────────
builder.Services.AddMassTransit(x =>
{
    // No consumers in Order Service — it only publishes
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
               name: "orders-db",
               tags: ["db", "postgres"]);

var app = builder.Build();

// Auto-migrate on startup (use a proper migration runner in production)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    await db.Database.MigrateAsync();
}

app.UseSwagger();

if (app.Environment.IsDevelopment())
    app.UseSwaggerUI();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
