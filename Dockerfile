# Build: docker build -t escape-room .
# Run:   docker run -p 8080:8080 -e ConnectionStrings__DefaultConnection="Host=...;Password=...;SSL Mode=Require" escape-room
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Escape-room/Escape-room.csproj Escape-room/
RUN dotnet restore Escape-room/Escape-room.csproj
COPY Escape-room/ Escape-room/
RUN dotnet publish Escape-room/Escape-room.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# The host's proxy terminates HTTPS and forwards the real scheme and client IP.
ENV ASPNETCORE_HTTP_PORTS=8080 \
    Proxy__Trusted=true
EXPOSE 8080
USER $APP_UID
# Point the host's health check at /health.
ENTRYPOINT ["dotnet", "Escape-room.dll"]
