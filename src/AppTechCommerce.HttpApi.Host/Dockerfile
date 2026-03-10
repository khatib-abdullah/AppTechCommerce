FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY NuGet.Config .
COPY common.props .
COPY src/ src/
RUN dotnet restore src/AppTechCommerce.HttpApi.Host/AppTechCommerce.HttpApi.Host.csproj
RUN dotnet publish src/AppTechCommerce.HttpApi.Host/AppTechCommerce.HttpApi.Host.csproj \
    -c Release --no-restore -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:80
ENTRYPOINT ["dotnet", "AppTechCommerce.HttpApi.Host.dll"]
