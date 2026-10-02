# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

# Layer caching: copy project files first
COPY ["Taxonomy.API/Taxonomy.API.csproj", "Taxonomy.API/"]
COPY ["Taxonomy.Application/Taxonomy.Application.csproj", "Taxonomy.Application/"]
COPY ["Taxonomy.Domain/Taxonomy.Domain.csproj", "Taxonomy.Domain/"]
COPY ["Taxonomy.Infrastructure/Taxonomy.Infrastructure.csproj", "Taxonomy.Infrastructure/"]

# Restore dependencies
RUN dotnet restore "Taxonomy.API/Taxonomy.API.csproj"

# Copy full source and publish
COPY . .
WORKDIR "/src/Taxonomy.API"
RUN dotnet publish "Taxonomy.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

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
ENTRYPOINT ["dotnet", "Taxonomy.API.dll"]
