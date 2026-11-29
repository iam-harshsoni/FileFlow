# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY . .

RUN dotnet restore "Uploads.Api/Uploads.Api.csproj"

RUN dotnet publish "Uploads.Api/Uploads.Api.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore \
    -p:UseAppHost=false

RUN ls -la /app/publish/appsettings*

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble AS final

WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

ENTRYPOINT ["dotnet", "Uploads.Api.dll"]