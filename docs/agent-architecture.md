# Agent Architecture

## Agent goal

The agent interprets a guest message and chooses the correct next action.

Possible outcomes:

- Answer directly
- Ask a clarification question
- Create a housekeeping request
- Create a maintenance request
- Provide menu information
- Provide policy guidance
- Escalate to a human staff workflow

## Workflow stages

```mermaid
flowchart TD
    start["Guest message received"] --> understand["Understand request"]
    understand --> classify["Classify intent + urgency"]
    classify --> extract["Extract entities"]
    extract --> retrieve["Retrieve knowledge and catalog context"]
    retrieve --> decide["Choose next action"]
    decide -->|answer| answer["Answer from knowledge"]
    decide -->|clarify| clarify["Ask follow-up question"]
    decide -->|request| create["Create service request"]
    decide -->|escalate| escalate["Escalate to staff"]
    answer --> publish["Publish workflow events"]
    clarify --> publish
    create --> publish
    escalate --> publish
    publish --> respond["Send live response"]
```

## Inputs

- Guest message text
- Chat session state
- Guest identity if known
- Room context if known
- Hotel service catalog data
- Retrieved knowledge snippets

## Outputs

- Classified intent
- Extracted room number and request attributes
- Selected workflow action
- Optional created service request
- Final guest response
- Execution trace and event stream

## Why the agent is deterministic-first

This project deliberately keeps critical workflow decisions partly deterministic:

- The LLM is used for understanding, extraction, summarization, and response quality.
- Business routing rules remain code-driven where possible.

Examples:

- If an issue is clearly maintenance-related, the service request category is not left entirely to free-form generation.
- If the room number is missing for a request that needs fulfillment, the system asks a follow-up question.
- If the guest asks for the menu, the structured menu model is the source of truth.

That balance keeps the system demo-friendly and safer to extend into production.
