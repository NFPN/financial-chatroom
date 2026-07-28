# FinancialChatRoom.Infrastructure

Implements all interfaces declared in Domain and wires up external systems. Depends on Domain and Application.

## Components

```mermaid
graph TD
    subgraph Persistence
        DB["ApplicationDbContext\n(IdentityDbContext)"]
        CMR["ChatMessageRepository"]
        CRR["ChatRoomRepository"]
    end

    subgraph Identity
        AU["ApplicationUser\n(extends IdentityUser)"]
    end

    subgraph Messaging
        PUB["RabbitMqPublisher\n(IRabbitMqPublisher)"]
        RMQS["RabbitMqSettings\n(Host/Port/User/Pass)"]
    end

    DB -- "DbSet ChatMessages" --> CMR
    DB -- "DbSet ChatRooms" --> CRR
    DB -- "IdentityDbContext" --> AU
    RMQS --> PUB
```

## Database

- **PostgreSQL** via `Npgsql` EF Core provider.
- Schema created at startup with `EnsureCreatedAsync()` — no EF migrations.
- `ApplicationDbContext` extends `IdentityDbContext<ApplicationUser>`, combining ASP.NET Identity tables with `ChatRooms` and `ChatMessages`.
- Constraints enforced: `Content` max 2000 chars, `UserName`/`Name` max 100 chars, cascade delete from room to messages.

## Identity

`ApplicationUser` lives here (not in Domain) because it carries the `IdentityUser` dependency. Password requirements are intentionally relaxed (no digit/uppercase/symbol, min 6 chars).

## RabbitMQ Publisher

`RabbitMqPublisher` is registered as a **Singleton** and lazily establishes its AMQP connection on the first publish using a `SemaphoreSlim` to prevent concurrent connection races. It serialises messages as JSON with persistent delivery.

## Registration

`AddInfrastructure(configuration)` registers everything above. Connection string comes from `ConnectionStrings:DefaultConnection`; RabbitMQ settings from the `RabbitMQ` config section.
