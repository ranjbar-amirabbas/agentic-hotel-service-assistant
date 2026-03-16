# hotel-guest-agentic-support-platform

An AI-powered, real-time hotel guest support and service orchestration platform built with .NET 10, SignalR, Kafka in KRaft mode, Qdrant-based RAG, and a visual demo UI.

## Why this project matters

Hotels handle a constant stream of repetitive but operationally important guest requests. This platform demonstrates how to replace basic phone-driven support with a real-time digital workflow that can:

- Understand guest intent
- Retrieve hotel-specific knowledge
- Decide the correct next action
- Create fulfillment requests
- Publish workflow events
- Stream the full execution trace to a demo UI

## Architecture summary

```mermaid
flowchart LR
    guest["Guest"] --> ui["Demo UI"]
    ui --> api["GuestChatAPI"]
    api --> hub["SignalR Hub"]
    api --> kafka["Kafka"]
    api --> db["PostgreSQL / SQL Server"]
    api --> agent["AgentCore"]
    agent --> catalog["ServiceCatalogService"]
    agent --> knowledge["KnowledgeService"]
    knowledge --> rag["RAG + Qdrant"]
    agent --> orchestrator["RequestOrchestrationService"]
    kafka --> notifier["NotificationService"]
```

## Proposed solution structure

```text
/src
  /BuildingBlocks
    /Common
    /EventBus
    /LLM
    /RAG
    /VectorStore
    /Realtime
    /Observability
    /Persistence
  /GuestChatAPI
  /AgentCore
  /KnowledgeService
  /ServiceCatalogService
  /RequestOrchestrationService
  /NotificationService
  /KnowledgeIngestionWorker
  /DemoUI
/tests
/docs
/docker-compose.yml
```

## Business value

- Reduces front-desk call volume for routine requests
- Improves operational routing for housekeeping and maintenance
- Gives staff a durable workflow and event trail
- Demonstrates applied agentic AI beyond toy chatbot interactions

## Main features

- .NET 10 modular backend
- Real-time guest chat with SignalR
- Agentic workflow orchestration
- RAG over hotel knowledge documents
- Kafka-based event publishing and consumption
- Configurable PostgreSQL or SQL Server persistence
- Visual demo UI for live workflow inspection

## Local setup

1. Start the infrastructure and app stack:

   ```bash
   docker compose up --build
   ```

2. Pull Ollama models if they are not already present:

   ```bash
   docker exec -it hotel-support-ollama ollama pull llama3.1:8b
   docker exec -it hotel-support-ollama ollama pull nomic-embed-text
   ```

3. Open:

- Demo UI: [http://localhost:8081](http://localhost:8081)
- API: [http://localhost:8080](http://localhost:8080)
- Kafka UI: [http://localhost:8085](http://localhost:8085)

## Demo scenarios

- Request fresh towels
- Ask for dinner menu
- Report broken AC
- Request bed sheet replacement
- Ask for late checkout
- Ask for breakfast hours

## Why agentic AI + RAG + Kafka

### Agentic AI

Hotel support must decide what to do, not only what to say.

### RAG

Policies, FAQs, SOPs, and menu information change over time and should remain externalized in knowledge documents.

### Kafka

Workflow milestones should be durable, observable, and replayable, especially for internal operations and auditability.

## Documentation

- [Documentation index](./docs/README.md)
- [Architecture](./docs/architecture.md)
- [Running the project](./docs/running-the-project.md)
- [Demo walkthrough](./docs/demo-walkthrough.md)

## Status

This repository contains a buildable, portfolio-oriented baseline with real orchestration, real retrieval infrastructure, and clear follow-up points for further production hardening.
