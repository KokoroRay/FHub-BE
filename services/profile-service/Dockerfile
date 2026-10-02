# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

# Layer caching: copy project files first
COPY ["Profile.API/Profile.API.csproj", "Profile.API/"]
COPY ["Profile.Application/Profile.Application.csproj", "Profile.Application/"]
COPY ["Profile.Domain/Profile.Domain.csproj", "Profile.Domain/"]
COPY ["Profile.Infrastructure/Profile.Infrastructure.csproj", "Profile.Infrastructure/"]

# Restore dependencies
RUN dotnet restore "Profile.API/Profile.API.csproj"

# Copy full source and publish
COPY . .
WORKDIR "/src/Profile.API"
RUN dotnet publish "Profile.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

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
ENTRYPOINT ["dotnet", "Profile.API.dll"]
