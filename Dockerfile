# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["Store003Api.Api/Store003Api.Api.csproj", "Store003Api.Api/"]
COPY ["Store003Api.Application/Store003Api.Application.csproj", "Store003Api.Application/"]
COPY ["Store003Api.Domain/Store003Api.Domain.csproj", "Store003Api.Domain/"]
COPY ["Store003Api.Infrastructure/Store003Api.Infrastructure.csproj", "Store003Api.Infrastructure/"]
RUN dotnet restore "Store003Api.Api/Store003Api.Api.csproj"

COPY . .
WORKDIR "/src/Store003Api.Api"
RUN dotnet build "Store003Api.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "Store003Api.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Store003Api.Api.dll"]
