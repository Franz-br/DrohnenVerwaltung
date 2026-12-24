FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY DroneInventory.Api/DroneInventory.Api.csproj DroneInventory.Api/
RUN dotnet restore DroneInventory.Api
COPY DroneInventory.Api/ DroneInventory.Api/
RUN dotnet publish DroneInventory.Api --no-restore -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# The database directory must belong to the unprivileged user the API runs as.
RUN mkdir /data && chown $APP_UID /data
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "DroneInventory.Api.dll"]
