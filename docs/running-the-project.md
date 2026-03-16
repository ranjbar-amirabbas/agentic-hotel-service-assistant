# Running The Project

## Prerequisites

- Docker and Docker Compose
- .NET 10 SDK

## Start the platform

```bash
docker compose up --build
```

## Optional Ollama model pull

The compose file starts Ollama, but models still need to be available locally or pulled inside the container. Example:

```bash
docker exec -it hotel-support-ollama ollama pull llama3.1:8b
docker exec -it hotel-support-ollama ollama pull nomic-embed-text
```

## URLs

- API: `http://localhost:8080`
- Demo UI: `http://localhost:8081`
- Kafka UI: `http://localhost:8085`
- Qdrant: `http://localhost:6333/dashboard`

## Local first-run sequence

1. Start the compose stack.
2. Let the API seed the relational database.
3. Let the ingestion worker index the markdown knowledge files.
4. Open the demo UI.
5. Run the predefined scenarios.

## Provider switching

Default local compose uses PostgreSQL. The codebase also supports SQL Server through `DatabaseProvider=SqlServer` and the SQL Server connection string.
