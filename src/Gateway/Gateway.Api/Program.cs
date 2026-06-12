using System.Text.Json.Nodes;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

builder.Services.AddHealthChecks();
builder.Services.AddHttpClient();

var app = builder.Build();

var swaggerServices = builder.Configuration
    .GetSection("SwaggerServices")
    .Get<Dictionary<string, string>>() ?? [];

app.UseRouting();
app.MapHealthChecks("/health");

app.UseSwaggerUI(options =>
{
    foreach (var (name, _) in swaggerServices)
    {
        var title = char.ToUpper(name[0]) + name[1..];
        options.SwaggerEndpoint($"/swagger/{name}/swagger.json", $"{title} API");
    }
    options.RoutePrefix = "swagger";
});

// Proxy each service's swagger.json, rewriting the servers URL to the gateway
// so "Try it out" requests are routed through YARP rather than directly to the service.
app.MapGet("/swagger/{service}/swagger.json", async (string service, HttpContext ctx, IHttpClientFactory factory) =>
{
    if (!swaggerServices.TryGetValue(service, out var origin))
        return Results.NotFound();

    var http = factory.CreateClient();
    try
    {
        var json = await http.GetStringAsync($"{origin.TrimEnd('/')}/swagger/v1/swagger.json");
        var doc = JsonNode.Parse(json)!;
        doc["servers"] = new JsonArray(
            new JsonObject { ["url"] = $"{ctx.Request.Scheme}://{ctx.Request.Host}" });
        return Results.Content(doc.ToJsonString(), "application/json");
    }
    catch (Exception ex)
    {
        return Results.Problem($"Could not reach '{service}' swagger endpoint: {ex.Message}");
    }
});

app.MapReverseProxy();

app.Run();
