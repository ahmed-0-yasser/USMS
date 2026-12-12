FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY Backend/USMS.API/USMS.API.csproj Backend/USMS.API/
COPY Backend/USMS.Core/USMS.Core.csproj Backend/USMS.Core/
COPY Backend/USMS.Infrastructure/USMS.Infrastructure.csproj Backend/USMS.Infrastructure/
RUN dotnet restore Backend/USMS.API/USMS.API.csproj
COPY . .
RUN dotnet publish Backend/USMS.API/USMS.API.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
COPY Frontend ./Frontend
ENV ASPNETCORE_URLS=http://+:8080
ENV Frontend__Path=/app/Frontend
EXPOSE 8080
ENTRYPOINT ["dotnet", "USMS.API.dll"]
