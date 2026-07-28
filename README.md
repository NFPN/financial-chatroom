# Financial Chatroom

A real-time browser-based chat application built with .NET 10, using Clean Architecture. Users can register, log in, chat in rooms, and request live stock quotes via bot commands.

## Features

- 🔐 User registration and login (ASP.NET Core Identity with cookie auth)
- 💬 Real-time messaging via SignalR
- 📈 Live stock quotes via `/stock=AAPL.US` command
- 🤖 Decoupled StockBot service communicating through RabbitMQ
- 🏠 Multiple chat rooms
- 📜 Last 50 messages per room, ordered by timestamp

## Quick Start (Docker)

```bash
docker compose up --build
```

Then open http://localhost:8080 in two browser windows and register two different users to test the chat.

> **RabbitMQ Management UI**: http://localhost:15672 (guest / guest)

## Stock Quote Command

In any chat room, type:
```
/stock=aapl.us
```
The bot will respond with the latest quote, e.g.:
```
AAPL.US quote is $186.19 per share
```

## Architecture

```
Domain  →  Application  →  Infrastructure  →  API
                                         →  Bot (Worker)
```

| Layer | Responsibility |
|-------|---------------|
| **Domain** | Entities (`ChatRoom`, `ChatMessage`), repository interfaces |
| **Application** | MediatR commands/queries, FluentValidation, DTOs |
| **Infrastructure** | EF Core + PostgreSQL, ASP.NET Identity, RabbitMQ publisher |
| **API** | SignalR hub, REST controllers, stock-response consumer, static frontend |
| **Bot** | RabbitMQ consumer → Stooq API → stock-response publisher |

## Message Flow

```
User → SignalR Hub → RabbitMQ (stock-commands)
                          ↓
                       StockBot → Stooq API
                          ↓
               RabbitMQ (stock-responses)
                          ↓
               API Consumer → DB + SignalR broadcast
```

## Local Development

### Prerequisites
- .NET 10 SDK
- Docker (for PostgreSQL + RabbitMQ)

```bash
# Start dependencies
docker compose up postgres rabbitmq -d

# Run API
cd src/FinancialChatRoom.Api
dotnet run

# Run Bot (separate terminal)
cd src/FinancialChatRoom.Bot
dotnet run
```

## Running Tests

```bash
dotnet test
```
