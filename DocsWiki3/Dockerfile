# ---------- сборка ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY DocsWiki/DocsWiki.csproj DocsWiki/
RUN dotnet restore DocsWiki/DocsWiki.csproj
COPY DocsWiki/ DocsWiki/
WORKDIR /src/DocsWiki

# Полная сборка с выводом ошибок компиляции (dotnet ef их не показывает)
RUN dotnet build -c Release --no-restore -v q -clp:ErrorsOnly

# Если папки Migrations нет, миграция создаётся автоматически при сборке образа
RUN dotnet tool install --global dotnet-ef --version 8.0.8
ENV PATH="${PATH}:/root/.dotnet/tools"
RUN if [ ! -d Migrations ]; then dotnet ef migrations add InitialCreate; fi

RUN dotnet publish -c Release -o /app/publish

# ---------- запуск ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "DocsWiki.dll"]
