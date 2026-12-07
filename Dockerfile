FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY server/Omut.Api/Omut.Api.csproj ./
RUN dotnet restore
COPY server/Omut.Api/ ./
RUN dotnet publish -c Release --no-restore -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish ./
COPY web/index.html ./wwwroot/index.html
ENV PORT=80 Hosting__RequirePostgres=true DOTNET_EnableDiagnostics=0
ENTRYPOINT ["dotnet", "Omut.Api.dll"]
