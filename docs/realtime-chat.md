# Realtime Chat

## Goal

Guests should see messages and workflow progress without refreshing the page.

## Technology choice

SignalR is used because it fits:

- Live chat updates
- Execution timeline streaming
- Multi-panel demo dashboards

## Real-time channels

The API broadcasts:

- Chat message updates
- Agent execution steps
- Retrieved knowledge snippets
- Service request creation notifications
- Final responses

## UI behavior

The demo UI contains:

- Chat panel for the guest conversation
- Execution timeline panel
- Knowledge retrieval panel
- Intent/entity panel
- Kafka event panel

When the workflow progresses, the UI updates all panels in near real time from SignalR messages.
