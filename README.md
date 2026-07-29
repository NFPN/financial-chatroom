# Financial Chatroom

[![License](https://img.shields.io/badge/license-Apache%202.0-blue.svg)](LICENSE)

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

```mermaid
flowchart TD
    Browser["🌐 Browser"]

    subgraph api["FinancialChatRoom.Api"]
        Hub["ChatHub\n(SignalR)"]
        Controllers["REST Controllers\n/auth · /rooms · /messages"]
        SRC["StockResponseConsumer\n(BackgroundService)"]
    end

    subgraph bot["FinancialChatRoom.Bot"]
        BotSvc["StockBotService\n(BackgroundService)"]
        StooqClient["StooqClient"]
    end

    RMQ[("RabbitMQ")]
    DB[("PostgreSQL")]
    StooqAPI["stooq.com\nCSV API"]

    Browser -- "WebSocket (SignalR)" --> Hub
    Browser -- "HTTP REST" --> Controllers
    Hub -- "chat message → save" --> DB
    Hub -- "stock-commands queue" --> RMQ
    Controllers -- "query / auth" --> DB
    SRC -- "save bot message" --> DB
    SRC -- "ReceiveMessage broadcast" --> Browser
    RMQ -- "stock-commands" --> BotSvc
    RMQ -- "stock-responses" --> SRC
    BotSvc --> StooqClient
    StooqClient -- "CSV HTTP GET" --> StooqAPI
    BotSvc -- "stock-responses queue" --> RMQ
```

| Layer              | Responsibility                                                          |
| ------------------ | ----------------------------------------------------------------------- |
| **Domain**         | Entities (`ChatRoom`, `ChatMessage`), repository interfaces             |
| **Application**    | MediatR commands/queries, FluentValidation, DTOs                        |
| **Infrastructure** | EF Core + PostgreSQL, ASP.NET Identity, RabbitMQ publisher              |
| **API**            | SignalR hub, REST controllers, stock-response consumer, static frontend |
| **Bot**            | RabbitMQ consumer → Stooq API → stock-response publisher                |

> See [`docs/`](docs/) for per-project deep-dives.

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

---

## Changelog

### v1.0

#### Initial Implementation

Core features from project requirements:

- **Clean Architecture** — Domain → Application → Infrastructure → Api/Bot layers
- **User auth** — register/login via ASP.NET Core Identity with cookie auth
- **Real-time chat** — SignalR hub with multiple chat rooms
- **Stock bot** — `/stock=XXX` command triggers decoupled bot via RabbitMQ
- **Stooq integration** — bot fetches live CSV quotes and broadcasts back to room
- **Message history** — last 50 messages per room, ordered by timestamp
- **Docker support** — `docker compose up --build` runs everything (API + Bot + PostgreSQL + RabbitMQ)
- **Tests** — unit tests (NSubstitute + FluentAssertions) and integration tests (Testcontainers)

#### Frontend & Fixes

- **Blazor Server frontend** (`FinancialChatRoom.Web`) — full UI with chat, rooms, login, and register pages
- **Auth fix** — replaced Blazor login with Razor Pages for correct cookie auth flow
- **SignalR fix** — join room after connection starts; added `onreconnected` handler
- **Docs** — Mermaid architecture diagrams and per-project deep-dives in `docs/`

#### Stability & Bot Improvements

- **Stooq PoW solver** — updated bot to handle Stooq's `q/d/l` endpoint proof-of-work challenge
- **Yahoo Finance fallback** — when Stooq is unavailable, the bot falls back to Yahoo Finance
- **EF Core migrations** — replaced `EnsureCreatedAsync` with proper EF migrations
- **Installer script** — added setup script for easier local onboarding
- **Input validation** — frontend prevents invalid/malformed stock commands from being sent
- **Docker cleanup** — renamed containers to include image type suffix; fixed duplicate `appsettings.json` at publish
