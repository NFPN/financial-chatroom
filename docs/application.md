# FinancialChatRoom.Application

Orchestration layer. Depends only on Domain. Contains all use-case logic via **MediatR** commands/queries and **FluentValidation** validators.

## Structure

```
Application/
├── Auth/
│   ├── Dtos/          RegisterDto, LoginDto
│   └── Validators/    RegisterValidator, LoginValidator
├── Chat/
│   ├── Commands/      SendMessageCommand + Handler
│   ├── Queries/       GetMessagesQuery + Handler
│   └── Dtos/          MessageDto
├── Stock/
│   └── Commands/      RequestStockQuoteCommand + Handler
└── DependencyInjection.cs
```

## Request Flow

```mermaid
flowchart LR
    Caller["API / Hub\n(IMediator.Send)"]

    subgraph Chat
        SMC["SendMessageCommand"]
        SMH["SendMessageHandler"]
        GMQ["GetMessagesQuery"]
        GMH["GetMessagesHandler"]
    end

    subgraph Stock
        RSQC["RequestStockQuoteCommand"]
        RSQH["RequestStockQuoteHandler"]
    end

    Caller --> SMC --> SMH --> IChatMessageRepository
    Caller --> GMQ --> GMH --> IChatMessageRepository
    Caller --> RSQC --> RSQH --> IRabbitMqPublisher
```

## Registration

`AddApplication()` (extension on `IServiceCollection`) registers MediatR handlers and all FluentValidation validators by scanning this assembly. Callers only need to call this one method.

## Notes

- `SendMessageHandler` persists the message and returns a `MessageDto` — the hub then broadcasts that DTO over SignalR.
- `RequestStockQuoteHandler` **only** publishes to the `stock-commands` queue and returns void — no DB write, no SignalR call.
- Validators are injected directly into controllers via `IValidator<T>`; they are not MediatR pipeline behaviours.
