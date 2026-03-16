FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY . .
RUN dotnet publish src/KnowledgeIngestionWorker/KnowledgeIngestionWorker.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
COPY docs /app/docs
ENTRYPOINT ["dotnet", "KnowledgeIngestionWorker.dll"]
