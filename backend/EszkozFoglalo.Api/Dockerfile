# Build lépés
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY EszkozFoglalo.Api.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app --no-restore

# Futtató lépés (kisebb image, SDK nélkül)
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
ENV UPLOAD_DIR=/app/uploads
# A feltöltött fotók mappája (volume kerül rá), az "app" felhasználó írhatja
RUN mkdir -p /app/uploads && chown app:app /app/uploads
EXPOSE 8080
# Nem root felhasználóként fut
USER app
ENTRYPOINT ["dotnet", "EszkozFoglalo.Api.dll"]
