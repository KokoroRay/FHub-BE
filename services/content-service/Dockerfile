# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

COPY ["Content.API/Content.API.csproj", "Content.API/"]
COPY ["Content.Application/Content.Application.csproj", "Content.Application/"]
COPY ["Content.Domain/Content.Domain.csproj", "Content.Domain/"]
COPY ["Content.Infrastructure/Content.Infrastructure.csproj", "Content.Infrastructure/"]

RUN dotnet restore "Content.API/Content.API.csproj"

COPY . .
WORKDIR "/src/Content.API"
RUN dotnet publish "Content.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Development

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Content.API.dll"]
