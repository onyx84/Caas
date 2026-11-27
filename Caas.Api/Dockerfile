# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Caas.Api/Caas.Api.csproj", "Caas.Api/"]
COPY ["Caas.Infrastructure/Caas.Infrastructure.csproj", "Caas.Infrastructure/"]
COPY ["Caas.Application/Caas.Application.csproj", "Caas.Application/"]
COPY ["Caas.Abstractions/Caas.Abstractions.csproj", "Caas.Abstractions/"]
COPY ["Caas.Domain/Caas.Domain.csproj", "Caas.Domain/"]
RUN dotnet restore "./Caas.Api/Caas.Api.csproj"
COPY . .
WORKDIR "/src/Caas.Api"
RUN dotnet build "./Caas.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Caas.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Caas.Api.dll"]
