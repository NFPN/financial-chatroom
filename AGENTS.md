# Financial Chat Room - Architecture & Development Guide

## Project Overview
A real-time financial chatroom application built with .NET 10 using Clean Architecture. Users can register, log in, chat in rooms, and request live stock quotes via `/stock` commands processed by a decoupled bot through RabbitMQ.

## Tech Stack
| Layer | Technology |
|-------|-----------|
| Runtime | .NET 10 |
| Framework | ASP.NET Core + SignalR |
| ORM | EF Core + SQL Server |
| Real-time | SignalR Hubs |
| Messaging | RabbitMQ |
| Auth | ASP.NET Identity |
| Validation | FluentValidation |
| Testing | xUnit + NSubstitute + FluentAssertions |

## Project Structure

```
financial-chatroom/
├── src/
│   ├── FinancialChatRoom.Domain/          # Entities, ValueObjects, Domain Interfaces, Events
│   ├── FinancialChatRoom.Application/     # DTOs, Use Cases, Validators, Interfaces
│   ├── FinancialChatRoom.Infrastructure/  # EF Core, Identity, RabbitMQ, Stooq API, SignalR integration
│   ├── FinancialChatRoom.Api/            # ASP.NET Core Web API, Controllers, SignalR Hubs, Program.cs
│   └── FinancialChatRoom.Bot/            # Decoupled Bot service - consumes stock commands via RabbitMQ
├── tests/
│   └── FinancialChatRoom.Tests/          # xUnit tests with NSubstitute mocks
├── FinancialChatRoom.sln
├── docker-compose.yml                    # API + Bot + RabbitMQ + SQL Server
└── README.md
```

## Key Components

### Domain (`FinancialChatRoom.Domain`)
- **Entities**: `User` (Identity), `ChatMessage`, `ChatRoom`, `StockQuote`
- **ValueObjects**: `StockCode`, `UserName`
- **Interfaces**: `IRepository<T>`, `IStooqApiClient`, `IRabbitMqPublisher`
- **Events**: `StockRequestedEvent`, `StockQuotedEvent`

### Application (`FinancialChatRoom.Application`)
- **Chat**: Commands/Queries for sending messages, getting last 50 messages
- **Stock**: `/stock` command handler → publishes to RabbitMQ
- **Authentication**: Registration/Login DTOs + validators
- **Validators**: FluentValidation rules for all inputs

### Infrastructure (`FinancialChatRoom.Infrastructure`)
- **Persistence**: `ApplicationDbContext`, EF Core migrations, SQLite/SQL Server config
- **Identity**: ASP.NET Identity setup with cookie auth
- **RabbitMQ**: Connection factory, publisher/consumer services
- **Stooq**: HTTP client wrapper for `https://stooq.com/q/l/?s={code}&f=sd2t2ohlcv&h&e=csv`

### API (`FinancialChatRoom.Api`)
- SignalR `/chatHub` hub for real-time messaging
- Auth endpoints: `/auth/register`, `/auth/login`
- Message history: `GET /messages?roomId=id&page=&limit=50`
- Stock command detection → publishes to RabbitMQ queue

### Bot (`FinancialChatRoom.Bot`)
- Background service consuming from `stock-commands` RabbitMQ queue
- Calls Stooq API, parses CSV response
- Publishes formatted quote back via SignalR + saves to DB as bot message
- Handles errors: invalid ticker, API failures → sends error message to chat

## Key Rules
1. **Stock commands** (`/stock=XXX`) are published to RabbitMQ only — NOT saved as messages
2. **Bot responses** ARE saved to DB as regular chat messages (author = "StockBot")
3. Only the **last 50 messages** ordered by timestamp are returned/shown
4. Bot is **decoupled** — runs as separate service consuming from message broker

## File Quick Reference
| What I Need | Look In |
|-------------|---------|
| User auth flow | `Infrastructure/Identity/`, `Application/Authentication/` |
| Chat messaging | `Api/Hubs/ChatHub.cs`, `Application/Chat/` |
| Stock commands | `Application/Stock/Handlers/`, `Infrastructure/RabbitMQ/` |
| API wrapper for Stooq | `Infrastructure/Stooq/IStooqApiClient.cs` |
| DB context + entities | `Infrastructure/Persistence/ApplicationDbContext.cs` |
| Bot logic | `Bot/Services/StockBotService.cs` |
