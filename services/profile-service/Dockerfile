# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

COPY ["Profile.API/Profile.API.csproj", "Profile.API/"]
COPY ["Profile.Application/Profile.Application.csproj", "Profile.Application/"]
COPY ["Profile.Domain/Profile.Domain.csproj", "Profile.Domain/"]
COPY ["Profile.Infrastructure/Profile.Infrastructure.csproj", "Profile.Infrastructure/"]

RUN dotnet restore "Profile.API/Profile.API.csproj"

COPY . .
WORKDIR "/src/Profile.API"
RUN dotnet publish "Profile.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Development

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Profile.API.dll"]
