# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY src/MaintenanceManagement.Web/MaintenanceManagement.Web.csproj src/MaintenanceManagement.Web/

RUN dotnet restore src/MaintenanceManagement.Web/MaintenanceManagement.Web.csproj

COPY . .

RUN dotnet publish src/MaintenanceManagement.Web/MaintenanceManagement.Web.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

EXPOSE 8080

ENV ASPNETCORE_HTTP_PORTS=8080

RUN mkdir -p /app/data && chown -R app:app /app/data

COPY --from=build /app/publish .

USER app

ENTRYPOINT ["dotnet", "MaintenanceManagement.Web.dll"]