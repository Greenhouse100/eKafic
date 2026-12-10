FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY eKafic.Model/eKafic.Model.csproj eKafic.Model/
COPY eKafic.Services/eKafic.Services.csproj eKafic.Services/
COPY eKafic.API/eKafic.API.csproj eKafic.API/
RUN dotnet restore eKafic.API/eKafic.API.csproj
COPY eKafic.Model/ eKafic.Model/
COPY eKafic.Services/ eKafic.Services/
COPY eKafic.API/ eKafic.API/
RUN dotnet publish eKafic.API/eKafic.API.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=5000
EXPOSE 5000
ENTRYPOINT ["dotnet", "eKafic.API.dll"]
