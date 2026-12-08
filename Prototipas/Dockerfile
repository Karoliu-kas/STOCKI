# ---------- 1 etapas: kompiliavimas (pilnas .NET SDK) ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Pirmiausia kopijuojami tik projektų failai ir atkuriami NuGet paketai.
# Taip Docker gali panaudoti šį sluoksnį iš talpyklos, kai keičiasi tik kodas.
COPY Stocki.Core/Stocki.Core.csproj Stocki.Core/
COPY Stocki.Services/Stocki.Services.csproj Stocki.Services/
COPY Stocki.Api/Stocki.Api.csproj Stocki.Api/
RUN dotnet restore Stocki.Api/Stocki.Api.csproj

# Tada kopijuojamas kodas ir paruošiama paleidžiama versija
COPY Stocki.Core/ Stocki.Core/
COPY Stocki.Services/ Stocki.Services/
COPY Stocki.Api/ Stocki.Api/
RUN dotnet publish Stocki.Api/Stocki.Api.csproj -c Release -o /app/publish --no-restore

# ---------- 2 etapas: vykdymas (tik ASP.NET runtime, be SDK) ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

# curl reikalingas docker-compose healthcheck'ui (/health)
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app

# Katalogas DB failui ir Data Protection raktams. Prie jo prijungiamas docker volume,
# todėl duomenys ir prisijungimai išlieka perkrovus ar perkūrus konteinerį.
RUN mkdir -p /app/data/keys && chown -R app:app /app/data

COPY --from=build /app/publish .

# Numatytosios reikšmės; jas galima perrašyti aplinkos kintamaisiais (.env / docker-compose.yml)
ENV ASPNETCORE_HTTP_PORTS=8080 \
    ConnectionStrings__Stocki="Data Source=/app/data/stocki.db" \
    DataProtection__KeysPath=/app/data/keys \
    UseHttpsRedirection=false

# Programa vykdoma ne root vartotoju (vartotojas "app" yra oficialiame .NET atvaizde)
USER app
EXPOSE 8080

ENTRYPOINT ["dotnet", "Stocki.Api.dll"]
