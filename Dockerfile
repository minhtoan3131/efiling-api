FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json ./
COPY src/EFiling.Api/EFiling.Api.csproj src/EFiling.Api/
RUN dotnet restore src/EFiling.Api/EFiling.Api.csproj

COPY src/EFiling.Api/ src/EFiling.Api/
RUN dotnet publish src/EFiling.Api/EFiling.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

RUN mkdir /app/data && chown $APP_UID /app/data

COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "EFiling.Api.dll"]
