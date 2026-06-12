# Reusable multi-stage Dockerfile for ASP.NET Core 8 microservices
# Build context must be the repo root so the Contracts project reference resolves.
# Usage: docker build -f src/Services/OrderService/Dockerfile -t order-service .

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files first for layer-cached restore
COPY src/Shared/Contracts/Contracts.csproj                               src/Shared/Contracts/
COPY src/Services/OrderService/OrderService.Api/OrderService.Api.csproj  src/Services/OrderService/OrderService.Api/

RUN dotnet restore src/Services/OrderService/OrderService.Api/OrderService.Api.csproj

# Copy remaining sources and publish
COPY src/Shared/Contracts/          src/Shared/Contracts/
COPY src/Services/OrderService/     src/Services/OrderService/

RUN dotnet publish src/Services/OrderService/OrderService.Api/OrderService.Api.csproj \
    -c Release -o /app/publish --no-restore

# ── Runtime image ────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

RUN apt-get update \
 && apt-get install -y --no-install-recommends curl \
 && rm -rf /var/lib/apt/lists/*

RUN addgroup --system appgroup \
 && adduser --system --ingroup appgroup appuser
USER appuser

COPY --from=build /app/publish .

EXPOSE 5001
ENTRYPOINT ["dotnet", "OrderService.Api.dll"]
