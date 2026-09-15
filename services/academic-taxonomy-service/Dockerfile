# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

# Layer caching: copy project files first
COPY ["Academic.Taxonomy.API/Academic.Taxonomy.API.csproj", "Academic.Taxonomy.API/"]
COPY ["Academic.Taxonomy.Application/Academic.Taxonomy.Application.csproj", "Academic.Taxonomy.Application/"]
COPY ["Academic.Taxonomy.Domain/Academic.Taxonomy.Domain.csproj", "Academic.Taxonomy.Domain/"]
COPY ["Academic.Taxonomy.Infrastructure/Academic.Taxonomy.Infrastructure.csproj", "Academic.Taxonomy.Infrastructure/"]

# Restore dependencies
RUN dotnet restore "Academic.Taxonomy.API/Academic.Taxonomy.API.csproj"

# Copy full source and publish
COPY . .
WORKDIR "/src/Academic.Taxonomy.API"
RUN dotnet publish "Academic.Taxonomy.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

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
ENTRYPOINT ["dotnet", "Academic.Taxonomy.API.dll"]
