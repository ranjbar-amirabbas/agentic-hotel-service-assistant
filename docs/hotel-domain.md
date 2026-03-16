# Hotel Domain

## Primary aggregates

### Guest

Represents a hotel guest interacting with the system.

### Room

Represents a room, room number, and occupancy context.

### Chat session

Represents a conversation between the guest and the platform.

### Service request

Represents an actionable request routed to operations, such as housekeeping or maintenance.

### Workflow execution

Represents the end-to-end AI orchestration trace for a guest request.

## Service request categories

- Housekeeping
- Maintenance
- FoodAndBeverage
- FrontDesk
- GeneralGuestService

## Important domain rules

- Requests that require fulfillment should have a room number.
- Maintenance issues can be marked urgent.
- Menu and FAQ queries can be answered directly when enough information is available.
- Late checkout questions may require both policy retrieval and request creation.
