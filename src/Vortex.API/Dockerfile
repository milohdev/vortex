FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["src/Vortex.API/Vortex.API.csproj", "src/Vortex.API/"]
COPY ["src/Vortex.Application/Vortex.Application.csproj", "src/Vortex.Application/"]
COPY ["src/Vortex.Domain/Vortex.Domain.csproj", "src/Vortex.Domain/"]
COPY ["src/Vortex.Infrastructure/Vortex.Infrastructure.csproj", "src/Vortex.Infrastructure/"]
RUN dotnet restore "src/Vortex.API/Vortex.API.csproj"
COPY . .
WORKDIR "/src/src/Vortex.API"
RUN dotnet build "./Vortex.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Vortex.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Vortex.API.dll"]
