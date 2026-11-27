# Stage 1: Build & Publish
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution and project files for layer caching
COPY ["src/EnergyMetering.API/EnergyMetering.API.csproj", "src/EnergyMetering.API/"]
COPY ["src/EnergyMetering.Application/EnergyMetering.Application.csproj", "src/EnergyMetering.Application/"]
COPY ["src/EnergyMetering.Domain/EnergyMetering.Domain.csproj", "src/EnergyMetering.Domain/"]
COPY ["src/EnergyMetering.Infrastructure/EnergyMetering.Infrastructure.csproj", "src/EnergyMetering.Infrastructure/"]

# Restore packages
RUN dotnet restore "src/EnergyMetering.API/EnergyMetering.API.csproj"

# Copy remaining source code
COPY . .

# Build and publish release
WORKDIR "/src/src/EnergyMetering.API"
RUN dotnet publish "EnergyMetering.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

# Npgsql probes native GSSAPI support on connect; install it to avoid load warnings.
RUN apt-get update \
    && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app
EXPOSE 8080
EXPOSE 8081

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish .

# Run as non-root user for security
USER $APP_UID

ENTRYPOINT ["dotnet", "EnergyMetering.API.dll"]
