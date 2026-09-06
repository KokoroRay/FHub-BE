# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

COPY ["Academic.Taxonomy.API/Academic.Taxonomy.API.csproj", "Academic.Taxonomy.API/"]
COPY ["Academic.Taxonomy.Application/Academic.Taxonomy.Application.csproj", "Academic.Taxonomy.Application/"]
COPY ["Academic.Taxonomy.Domain/Academic.Taxonomy.Domain.csproj", "Academic.Taxonomy.Domain/"]
COPY ["Academic.Taxonomy.Infrastructure/Academic.Taxonomy.Infrastructure.csproj", "Academic.Taxonomy.Infrastructure/"]

RUN dotnet restore "Academic.Taxonomy.API/Academic.Taxonomy.API.csproj"

COPY . .
WORKDIR "/src/Academic.Taxonomy.API"
RUN dotnet publish "Academic.Taxonomy.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Development

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Academic.Taxonomy.API.dll"]
