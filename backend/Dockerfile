# ── Stage 1: Build ─────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restore: copy only the project file first to leverage Docker layer cache.
# The restore layer is NOT re-run unless ScorePrediction.API.csproj changes.
COPY ScorePrediction.API.csproj .
RUN dotnet restore ScorePrediction.API.csproj

# Copy remaining source and publish
COPY . .
RUN dotnet publish ScorePrediction.API.csproj \
        -c Release \
        -o /app/publish \
        --no-restore

# ── Stage 2: Runtime ───────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Install libgomp1 required by ML.NET FastTree native binaries on Linux
RUN apt-get update \
    && apt-get install -y --no-install-recommends libgomp1 \
    && rm -rf /var/lib/apt/lists/*

# Copy published output from the build stage
COPY --from=build /app/publish .

# Create writable directories for the CSV mount-point and ML model persistence
RUN mkdir -p /app/data /app/mlmodel

# .NET 8 ASP.NET Core Docker images default to port 8080 (ASPNETCORE_HTTP_PORTS=8080)
EXPOSE 8080

ENTRYPOINT ["dotnet", "ScorePrediction.API.dll"]
