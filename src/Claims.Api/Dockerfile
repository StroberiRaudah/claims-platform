FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Claims.Api/Claims.Api.csproj src/Claims.Api/
RUN dotnet restore src/Claims.Api/Claims.Api.csproj
COPY src/Claims.Api/ src/Claims.Api/
RUN dotnet publish src/Claims.Api/Claims.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Claims.Api.dll"]
