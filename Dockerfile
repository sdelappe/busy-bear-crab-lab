# ---- Build stage: full .NET SDK ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore packages first so Docker can cache this step
COPY Directory.Build.props ./
COPY busy_bear_console_app_v3/busy_bear_console_app_v3.csproj busy_bear_console_app_v3/
RUN dotnet restore busy_bear_console_app_v3/busy_bear_console_app_v3.csproj

# Copy the rest and publish a Release build
COPY . .
RUN dotnet publish busy_bear_console_app_v3/busy_bear_console_app_v3.csproj -c Release -o /app --no-restore

# ---- Runtime stage: small image with just the .NET runtime ----
FROM mcr.microsoft.com/dotnet/runtime:10.0

# Fonts for the charts (OxyPlot/ImageSharp look for installed system fonts)
RUN apt-get update \
 && apt-get install -y --no-install-recommends fonts-liberation fontconfig \
 && rm -rf /var/lib/apt/lists/*

WORKDIR /app
COPY --from=build /app .

ENV BUSYBEAR_OUTPUT_DIR=/app/output
USER $APP_UID
ENTRYPOINT ["dotnet", "busy_bear_console_app_v3.dll"]