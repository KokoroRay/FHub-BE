# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

COPY ["Governance.API/Governance.API.csproj", "Governance.API/"]
COPY ["Governance.Application/Governance.Application.csproj", "Governance.Application/"]
COPY ["Governance.Domain/Governance.Domain.csproj", "Governance.Domain/"]
COPY ["Governance.Infrastructure/Governance.Infrastructure.csproj", "Governance.Infrastructure/"]

RUN dotnet restore "Governance.API/Governance.API.csproj"

COPY . .
WORKDIR "/src/Governance.API"
RUN dotnet publish "Governance.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Development

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Governance.API.dll"]
