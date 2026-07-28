# FinancialChatRoom.Domain

The innermost layer. Contains only plain C# — no framework dependencies. Everything else depends on this project; it depends on nothing.

## Contents

- **Entities** — `ChatRoom`, `ChatMessage`
- **Interfaces** — `IChatMessageRepository`, `IChatRoomRepository`, `IRabbitMqPublisher`

## Entity Model

```mermaid
erDiagram
    ChatRoom {
        Guid    Id
        string  Name
    }
    ChatMessage {
        Guid     Id
        string   Content
        string   UserName
        Guid     RoomId
        DateTime CreatedAt
    }

    ChatRoom ||--o{ ChatMessage : "has many"
```

`ChatMessage.UserName` stores either the authenticated user's name or `"StockBot"` for bot-generated quotes. There is no `User` entity here — identity is handled by `ApplicationUser` in the Infrastructure layer.

## Key Rules Encoded Here

- `ChatMessage.Id` and `ChatRoom.Id` default to `Guid.NewGuid()` at construction.
- `ChatMessage.CreatedAt` defaults to `DateTime.UtcNow` at construction.
- `IChatMessageRepository.GetLastMessagesAsync` enforces the 50-message cap at the interface level (default `count = 50`).
