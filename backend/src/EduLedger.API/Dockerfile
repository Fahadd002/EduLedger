FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/EduLedger.API/EduLedger.API.csproj", "src/EduLedger.API/"]
COPY ["src/EduLedger.Application/EduLedger.Application.csproj", "src/EduLedger.Application/"]
COPY ["src/EduLedger.Domain/EduLedger.Domain.csproj", "src/EduLedger.Domain/"]
COPY ["src/EduLedger.Infrastructure/EduLedger.Infrastructure.csproj", "src/EduLedger.Infrastructure/"]
RUN dotnet restore "src/EduLedger.API/EduLedger.API.csproj"

COPY ./src/ ./src/
WORKDIR "/src/src/EduLedger.API"
RUN dotnet build "EduLedger.API.csproj" -c Release -o /app/build --no-restore

FROM build AS publish
RUN dotnet publish "EduLedger.API.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "EduLedger.API.dll"]
