FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 5002

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["src/DriverService/DriverService.csproj", "src/DriverService/"]
COPY ["src/Shared/Contracts/Shared.Contracts.csproj", "src/Shared/Contracts/"]
RUN dotnet restore "src/DriverService/DriverService.csproj"
COPY . .
RUN dotnet build "src/DriverService/DriverService.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "src/DriverService/DriverService.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "DriverService.dll"]
