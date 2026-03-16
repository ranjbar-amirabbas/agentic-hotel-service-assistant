# RAG Pipeline

## Purpose

The RAG pipeline gives the agent access to hotel-specific knowledge that should not be hardcoded into prompts.

Examples:

- Breakfast policy
- Late checkout policy
- Hotel FAQ
- Maintenance SOP notes
- Housekeeping guide
- Service catalog descriptions

## Ingestion steps

1. Load markdown documents from `docs/hotel-knowledge/`
2. Parse the document metadata and sections
3. Chunk content into retrieval units
4. Generate embeddings through the configured LLM provider
5. Upsert vectors into Qdrant
6. Store document metadata in the relational database

## Retrieval steps

1. Generate an embedding for the guest query
2. Search the vector store
3. Rank the top matching chunks
4. Build a compact context block
5. Pass the context to the agent reasoning stage

## Why use both Qdrant and relational metadata

Qdrant is used for semantic retrieval. The relational database stores:

- Document source path
- Title
- Tags
- Version hash
- Ingestion timestamp

That gives developers traceability and supports re-ingestion workflows.

## Example

Guest message:

> Can I get a late checkout tomorrow?

Likely retrieval hits:

- `late-checkout-policy.md`
- `hotel-faq.md`

The agent then decides whether it can answer directly, ask for a room number, or create a front-desk request.
