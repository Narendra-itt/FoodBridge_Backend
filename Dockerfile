FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY FoodBridge.slnx ./
COPY src/FoodBridge.Domain/FoodBridge.Domain.csproj src/FoodBridge.Domain/
COPY src/FoodBridge.Application/FoodBridge.Application.csproj src/FoodBridge.Application/
COPY src/FoodBridge.Infrastructure/FoodBridge.Infrastructure.csproj src/FoodBridge.Infrastructure/
COPY src/FoodBridge.API/FoodBridge.API.csproj src/FoodBridge.API/
RUN dotnet restore src/FoodBridge.API/FoodBridge.API.csproj

COPY src/ src/
RUN dotnet publish src/FoodBridge.API/FoodBridge.API.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN mkdir -p /var/foodbridge/uploads
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
ENV Storage__UploadsPath=/var/foodbridge/uploads
EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
  CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "FoodBridge.API.dll"]
