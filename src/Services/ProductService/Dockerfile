FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY src/Shared/Contracts/Contracts.csproj                                   src/Shared/Contracts/
COPY src/Services/ProductService/ProductService.Api/ProductService.Api.csproj src/Services/ProductService/ProductService.Api/

RUN dotnet restore src/Services/ProductService/ProductService.Api/ProductService.Api.csproj

COPY src/Shared/Contracts/           src/Shared/Contracts/
COPY src/Services/ProductService/    src/Services/ProductService/

RUN dotnet publish src/Services/ProductService/ProductService.Api/ProductService.Api.csproj \
    -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

RUN apt-get update \
 && apt-get install -y --no-install-recommends curl \
 && rm -rf /var/lib/apt/lists/*

RUN addgroup --system appgroup \
 && adduser --system --ingroup appgroup appuser
USER appuser

COPY --from=build /app/publish .

EXPOSE 5002
ENTRYPOINT ["dotnet", "ProductService.Api.dll"]
