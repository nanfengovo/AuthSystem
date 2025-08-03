# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy csproj files and restore dependencies
COPY ["src/AuthSystem.API/AuthSystem.API.csproj", "src/AuthSystem.API/"]
COPY ["src/AuthSystem.Application/AuthSystem.Application.csproj", "src/AuthSystem.Application/"]
COPY ["src/AuthSystem.Domain/AuthSystem.Domain.csproj", "src/AuthSystem.Domain/"]
COPY ["src/AuthSystem.Infrastructure/AuthSystem.Infrastructure.csproj", "src/AuthSystem.Infrastructure/"]

RUN dotnet restore "src/AuthSystem.API/AuthSystem.API.csproj"

# Copy source code and build
COPY . .
WORKDIR "/src/src/AuthSystem.API"
RUN dotnet build "AuthSystem.API.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "AuthSystem.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# Create logs directory
RUN mkdir -p /app/logs

# Copy published app
COPY --from=publish /app/publish .

# Expose port
EXPOSE 8080

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
  CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "AuthSystem.API.dll"]