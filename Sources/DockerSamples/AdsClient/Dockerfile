# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# This stage is used when running from VS in fast mode (Default for Debug configuration)
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS base
USER $APP_UID
WORKDIR /app


# This stage is used to build the service project
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release

# Access to DevOps Server Feed TcBase (Beckhoff internal)
ARG NuGetPackageSourceCredentials_TcBase
ENV NuGetPackageSourceCredentials_TcBase=$NuGetPackageSourceCredentials_TcBase
ARG PAT
ENV PAT=$PAT
RUN echo "NuGetPackageSourceCredentials_TcBase: $NuGetPackageSourceCredentials_TcBase"
RUN echo "PAT: $PAT"

WORKDIR /src
COPY ["./NuGet.Config", "AdsClient/"]
COPY ["AdsClient/AdsClient.csproj", "AdsClient/"]
RUN dotnet restore "./AdsClient/AdsClient.csproj"
COPY . .
WORKDIR "/src/AdsClient"

# Clear all nuget caches
RUN dotnet nuget locals all --clear
RUN dotnet build "./AdsClient.csproj" -c $BUILD_CONFIGURATION -o /app/build

# This stage is used to publish the service project to be copied to the final stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./AdsClient.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

EXPOSE 48898/tcp
EXPOSE 48899/udp

ENTRYPOINT ["dotnet", "AdsClient.dll"]