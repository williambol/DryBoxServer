FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

# Always build on the runner's native platform; the published output is
# framework-dependent (architecture neutral), so arm64 images need no emulation.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["DryboxServer/DryboxServer.csproj", "DryboxServer/"]
RUN dotnet restore "DryboxServer/DryboxServer.csproj"
COPY . .
WORKDIR "/src/DryboxServer"
RUN dotnet publish "./DryboxServer.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "DryboxServer.dll"]
