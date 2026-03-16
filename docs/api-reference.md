# API Reference

## Chat

### `POST /api/chat/message`

Accepts a guest message, persists it, and publishes a `GuestMessageReceived` event.

### `GET /api/chat/session/{id}`

Returns chat history and workflow snapshots for a session.

## Workflow

### `GET /api/workflow/task/{id}`

Returns the workflow execution state for a task.

### `GET /api/demo/execution/{taskId}`

Returns the detailed execution trace used by the demo UI.

## Service requests

### `GET /api/service-requests/{id}`

Returns a service request including status, category, and fulfillment notes.

## Knowledge

### `GET /api/knowledge/search?q=`

Executes a debug retrieval query against the RAG pipeline.

## Catalog

### `GET /api/catalog/services`

Returns the hotel service catalog.

### `GET /api/catalog/menu`

Returns the room service menu.
