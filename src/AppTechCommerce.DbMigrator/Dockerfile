FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY NuGet.Config .
COPY common.props .
COPY src/ src/
RUN dotnet restore src/AppTechCommerce.DbMigrator/AppTechCommerce.DbMigrator.csproj
RUN dotnet publish src/AppTechCommerce.DbMigrator/AppTechCommerce.DbMigrator.csproj \
    -c Release --no-restore -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "AppTechCommerce.DbMigrator.dll"]
