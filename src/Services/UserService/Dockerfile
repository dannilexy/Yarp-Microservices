FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY src/Shared/Contracts/Contracts.csproj                             src/Shared/Contracts/
COPY src/Services/UserService/UserService.Api/UserService.Api.csproj   src/Services/UserService/UserService.Api/

RUN dotnet restore src/Services/UserService/UserService.Api/UserService.Api.csproj

COPY src/Shared/Contracts/        src/Shared/Contracts/
COPY src/Services/UserService/    src/Services/UserService/

RUN dotnet publish src/Services/UserService/UserService.Api/UserService.Api.csproj \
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

EXPOSE 5003
ENTRYPOINT ["dotnet", "UserService.Api.dll"]
