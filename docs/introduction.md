# Introduction

`hotel-guest-agentic-support-platform` is a production-style portfolio project that demonstrates how to build a serious AI-assisted guest support platform for hotels with .NET 10, Kafka, SignalR, RAG, and modular backend design.

## What problem it solves

Hotels receive a large volume of repetitive requests that do not require a phone call to reception:

- Fresh towels
- Extra pillows
- Breakfast hours
- Late checkout
- Room service menu questions
- Maintenance issues such as AC failures

This platform turns those requests into a real-time digital support flow. A guest sends a natural-language message, the system understands intent, retrieves hotel-specific knowledge, decides whether it can answer directly or create a task, publishes workflow events, and shows the end-to-end execution in a visual demo UI.

## Why this project exists

This codebase is designed for three audiences:

1. Engineers onboarding into an AI-enabled .NET platform.
2. Hiring managers evaluating architecture, backend depth, and applied AI systems design.
3. Product or demo audiences who need a visible, live walkthrough of the workflow.

## Core pillars

- Modular .NET 10 architecture
- Agentic AI orchestration rather than simple prompt/response chat
- Real RAG over hotel knowledge documents
- Real-time chat using SignalR
- Event-driven workflow using Kafka in KRaft mode
- Relational persistence for workflow state and service requests
- Rich onboarding documentation

## Project layout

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
  /AgentCore
  /KnowledgeService
  /ServiceCatalogService
  /RequestOrchestrationService
  /NotificationService
  /GuestChatAPI
  /KnowledgeIngestionWorker
  /DemoUI
/tests
/docs
```

## First run path

If you want the fastest path to understanding the project:

1. Read [architecture.md](./architecture.md).
2. Read [agent-architecture.md](./agent-architecture.md).
3. Read [running-the-project.md](./running-the-project.md).
4. Open the demo UI and run the scenarios in [demo-walkthrough.md](./demo-walkthrough.md).
