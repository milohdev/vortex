FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Vortex/Vortex.csproj src/Vortex/
RUN dotnet restore src/Vortex/Vortex.csproj
COPY . .
RUN dotnet publish src/Vortex/Vortex.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Vortex.dll"]
