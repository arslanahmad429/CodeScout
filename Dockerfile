# Multi-stage Dockerfile for CodeScout Sentinel (Google Cloud Run Ready)
# Generated according to google-cloud-suite specifications

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project definition files and restore dependencies
COPY ["CodeScout.Core/CodeScout.Core.csproj", "CodeScout.Core/"]
COPY ["CodeScoutWeb/CodeScoutWeb.csproj", "CodeScoutWeb/"]
RUN dotnet restore "CodeScoutWeb/CodeScoutWeb.csproj"

# Copy remaining source code and publish release build
COPY . .
WORKDIR "/src/CodeScoutWeb"
RUN dotnet publish "CodeScoutWeb.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage optimized for Google Cloud Run
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Google Cloud Run injects the PORT environment variable (default 8080)
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "CodeScoutWeb.dll"]
