# FAQ

## Is this a microservices system?

Not yet. It is a modular platform with event-driven boundaries. That keeps local development practical while preserving future service extraction paths.

## Why not rely only on the LLM?

Because hotel support requires deterministic workflow decisions, auditable state, and structured operational data.

## Why use Kafka for a local demo?

Because event-driven architecture is part of the product story. Kafka makes the internal workflow visible and realistic.

## Why use Qdrant?

Qdrant is simple to run locally, works well for semantic search demos, and keeps the RAG pipeline explicit.
