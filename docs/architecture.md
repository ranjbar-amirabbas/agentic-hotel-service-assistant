# Architecture

## Solution structure

```text
hotel-guest-agentic-support-platform.sln
├── src
│   ├── BuildingBlocks
│   │   ├── Common
│   │   ├── EventBus
│   │   ├── LLM
│   │   ├── RAG
│   │   ├── VectorStore
│   │   ├── Realtime
│   │   ├── Observability
│   │   └── Persistence
│   ├── AgentCore
│   ├── KnowledgeService
│   ├── ServiceCatalogService
│   ├── RequestOrchestrationService
│   ├── NotificationService
│   ├── GuestChatAPI
│   ├── KnowledgeIngestionWorker
│   └── DemoUI
├── tests
│   ├── DomainTests
│   ├── AgentCoreTests
│   ├── RagTests
│   ├── EventBusTests
│   └── ApiTests
└── docs
```

## High-level runtime view

```mermaid
flowchart LR
    guest["Guest in Demo UI"] --> ui["Demo UI"]
    ui --> api["GuestChatAPI"]
    api --> db["Relational Database"]
    api --> kafka["Kafka (KRaft)"]
    api --> signalr["SignalR Hub"]
    api --> orchestrator["AgentCore + RequestOrchestrationService"]
    orchestrator --> rag["RAG Pipeline"]
    rag --> qdrant["Qdrant Vector Store"]
    rag --> docs["Hotel Knowledge Docs"]
    orchestrator --> catalog["ServiceCatalogService"]
    orchestrator --> llm["OpenAI-compatible / Ollama LLM"]
    orchestrator --> kafka
    kafka --> api
    signalr --> ui
    worker["KnowledgeIngestionWorker"] --> docs
    worker --> llm
    worker --> qdrant
    worker --> db
```

## Design principles

### Modular monolith with explicit boundaries

The project is intentionally structured as a modular platform rather than a distributed microservice fleet. This keeps local development practical while still separating:

- Shared infrastructure
- Domain services
- Orchestration logic
- UI concerns

### Event-driven workflow

Guest messages and orchestration milestones are published as Kafka events. This enables:

- Workflow replay and debugging
- Decoupled notifications
- Clear auditability
- Straightforward future expansion into more deployable services

### Agentic orchestration

The AI layer is not treated as a single prompt. The workflow explicitly executes:

1. Message understanding
2. Intent classification
3. Entity extraction
4. Retrieval
5. Decision selection
6. Tool execution
7. Final response generation

### Dual knowledge sources

The agent uses both:

- Structured relational data for services and menu items
- RAG over operational documents and hotel policies

That combination is important because not all hotel knowledge should be embedded, and not all workflow decisions should come from unstructured text.
