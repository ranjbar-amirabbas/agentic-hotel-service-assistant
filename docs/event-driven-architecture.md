# Event-Driven Architecture

## Why Kafka is used

Kafka is included because the platform needs more than request-response APIs. It benefits from:

- Durable workflow events
- Decoupled notifications
- Replayable execution history
- Clear boundaries for future service decomposition

## Kafka topics

| Topic | Purpose |
| --- | --- |
| `guest-chat-events` | Inbound guest messages and chat-level events |
| `agent-workflow-events` | Classification, retrieval, and decision milestones |
| `service-request-events` | Created housekeeping, maintenance, and guest service requests |
| `notification-events` | Events intended for SignalR/demo push notifications |
| `dead-letter-events` | Failed events with error context |

## Event envelope

Each event carries:

- `EventId`
- `EventType`
- `OccurredAtUtc`
- `CorrelationId`
- `ChatSessionId`
- `GuestId`
- `RoomNumber`
- `Payload`

## Consumer groups

Recommended local consumer groups:

- `hotel-support-workflow`
- `hotel-support-notifications`
- `hotel-support-demo-observers`

## Dead-letter strategy

When an event cannot be processed after retry attempts:

1. The failure is logged with correlation metadata.
2. The original event plus error details are published to `dead-letter-events`.
3. The workflow execution log is updated for demo inspection.

## Example flow

```mermaid
sequenceDiagram
    participant UI as Demo UI
    participant API as GuestChatAPI
    participant Kafka as Kafka
    participant WF as Workflow Consumer
    participant Notifier as Notification Consumer

    UI->>API: POST /api/chat/message
    API->>Kafka: GuestMessageReceived
    Kafka->>WF: Consume guest message
    WF->>Kafka: GuestIntentClassified
    WF->>Kafka: KnowledgeRetrieved
    WF->>Kafka: ServiceRequestCreated
    WF->>Kafka: GuestResponseGenerated
    Kafka->>Notifier: Consume notification event
    Notifier->>API: Push update through SignalR
    API->>UI: Live execution update
```
