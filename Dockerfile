FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY KnowledgeTesting.Core/KnowledgeTesting.Core.csproj KnowledgeTesting.Core/
COPY KnowledgeTesting.Api/KnowledgeTesting.Api.csproj KnowledgeTesting.Api/
RUN dotnet restore KnowledgeTesting.Api/KnowledgeTesting.Api.csproj
COPY KnowledgeTesting.Core/ KnowledgeTesting.Core/
COPY KnowledgeTesting.Api/ KnowledgeTesting.Api/
RUN dotnet publish KnowledgeTesting.Api/KnowledgeTesting.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "KnowledgeTesting.Api.dll"]
