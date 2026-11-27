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
EXPOSE 8080
# Nem root felhasználóként fut
USER app
ENTRYPOINT ["dotnet", "EszkozFoglalo.Api.dll"]
