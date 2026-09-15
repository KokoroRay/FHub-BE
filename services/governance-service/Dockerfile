# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

# Layer caching: copy project files first
COPY ["Governance.API/Governance.API.csproj", "Governance.API/"]
COPY ["Governance.Application/Governance.Application.csproj", "Governance.Application/"]
COPY ["Governance.Domain/Governance.Domain.csproj", "Governance.Domain/"]
COPY ["Governance.Infrastructure/Governance.Infrastructure.csproj", "Governance.Infrastructure/"]

# Restore dependencies
RUN dotnet restore "Governance.API/Governance.API.csproj"

# Copy full source and publish
COPY . .
WORKDIR "/src/Governance.API"
RUN dotnet publish "Governance.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage: Chiseled (Distroless for .NET)
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080
ENV ASPNETCORE_ENVIRONMENT=Development

# Drop root privileges (chiseled non-root user $APP_UID)
USER $APP_UID

COPY --from=build --chown=$APP_UID:$APP_UID /app/publish .

# Exec form for PID 1 signal handling & graceful shutdown
ENTRYPOINT ["dotnet", "Governance.API.dll"]
