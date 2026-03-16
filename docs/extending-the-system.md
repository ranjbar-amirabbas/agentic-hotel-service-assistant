# Extending The System

## Add a new hotel service

1. Add a new seeded service category or item in the persistence seed data.
2. Update request routing logic if it requires a new workflow branch.
3. Add or update knowledge documents if policy context is needed.
4. Add tests for classification and service request creation.

## Add a new menu item

1. Add the menu item in the seed data.
2. Add any policy text to the knowledge docs if required.
3. Verify the menu endpoint and demo panel render the item.

## Add a new knowledge document

1. Create a markdown file under `docs/hotel-knowledge/`.
2. Restart or rerun the ingestion worker.
3. Verify the document metadata exists in the database.
4. Query `/api/knowledge/search?q=...` to confirm retrieval.

## Change the LLM provider

The project uses an OpenAI-compatible abstraction. To switch providers:

1. Update `Llm:Provider`.
2. Update `Llm:BaseUrl`.
3. Update the model names.
4. Confirm both chat and embedding endpoints are compatible.

## Add a new tool

Typical tool additions:

- Reservation lookup
- Loyalty profile lookup
- Human escalation handoff
- Real room service ordering

Add the tool interface in `AgentCore`, implement it in the corresponding service module, then update the agent decision stage and tests.
