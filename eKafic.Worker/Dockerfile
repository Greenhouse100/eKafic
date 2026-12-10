FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY eKafic.Model/eKafic.Model.csproj eKafic.Model/
COPY eKafic.Worker/eKafic.Worker.csproj eKafic.Worker/
RUN dotnet restore eKafic.Worker/eKafic.Worker.csproj
COPY eKafic.Model/ eKafic.Model/
COPY eKafic.Worker/ eKafic.Worker/
RUN dotnet publish eKafic.Worker/eKafic.Worker.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "eKafic.Worker.dll"]
