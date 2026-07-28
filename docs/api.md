# FinancialChatRoom.Api

The entry point for browser clients. Hosts REST controllers, the SignalR hub, a RabbitMQ background consumer, and the static frontend.

## Endpoints

| Method | Path | Auth | Description |
|--------|------|------|-------------|
| `POST` | `/auth/register` | ❌ | Create account |
| `POST` | `/auth/login` | ❌ | Issue session cookie |
| `POST` | `/auth/logout` | ✅ | Clear session cookie |
| `GET` | `/auth/me` | ✅ | Current user info |
| `GET` | `/rooms` | ✅ | List all chat rooms |
| `GET` | `/messages?roomId=` | ✅ | Last 50 messages for a room |
| `WS` | `/chatHub` | ✅ | SignalR hub |

Authentication is cookie-based. The cookie middleware returns **401/403** (not redirects) for API clients.

## SignalR Hub — `ChatHub`

```mermaid
sequenceDiagram
    participant Client
    participant ChatHub
    participant MediatR
    participant DB
    participant RabbitMQ

    Client->>ChatHub: JoinRoom(roomId)
    ChatHub->>ChatHub: AddToGroup(roomId)

    alt Regular message
        Client->>ChatHub: SendMessage(roomId, content)
        ChatHub->>MediatR: SendMessageCommand
        MediatR->>DB: INSERT ChatMessage
        ChatHub->>Client: ReceiveMessage(MessageDto) [broadcast to room]
    else /stock=XXX command
        Client->>ChatHub: SendMessage(roomId, "/stock=aapl.us")
        ChatHub->>MediatR: RequestStockQuoteCommand
        MediatR->>RabbitMQ: publish → stock-commands
        Note over ChatHub: No message saved, no broadcast yet
    end
```

## Stock Response Consumer — `StockResponseConsumerService`

Background service that completes the stock quote loop:

```mermaid
sequenceDiagram
    participant RabbitMQ
    participant Consumer as StockResponseConsumer
    participant DB
    participant SignalR

    RabbitMQ-->>Consumer: stock-responses message
    Consumer->>DB: SendMessageCommand (UserName="StockBot")
    Consumer->>SignalR: ReceiveMessage broadcast to room
    Consumer->>RabbitMQ: BasicAck
```

Both `ChatHub` and `StockResponseConsumerService` are retry-tolerant at startup — the consumer retries the RabbitMQ connection up to 10 times with 5-second gaps.

## Static Frontend

`wwwroot/` contains a minimal HTML/JS frontend served via `UseDefaultFiles` + `UseStaticFiles`. It is intentionally simple — the project is backend-focused.
