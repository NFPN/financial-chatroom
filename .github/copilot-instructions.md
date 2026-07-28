# Copilot Instructions — Financial Chatroom

## Build & Test

```bash
# Build all projects
dotnet build

# Run all tests (unit + integration)
dotnet test

# Run only unit tests (no Docker required)
dotnet test tests/FinancialChatRoom.Tests

# Run only integration tests (requires Docker for Testcontainers)
dotnet test tests/FinancialChatRoom.IntegrationTests

# Run a single test class
dotnet test --filter "FullyQualifiedName~SendMessageHandlerTests"

# Run a single test method
dotnet test --filter "FullyQualifiedName~SendMessageHandlerTests.Handle_ValidCommand_CallsRepositoryAndReturnsDto"
```

## Architecture

Clean Architecture: `Domain → Application → Infrastructure → {Api, Bot}`

The **API** and **Bot** are two separate services that communicate exclusively through RabbitMQ:

```
User → SignalR Hub (API)
         → publishes to "stock-commands" queue
                  → StockBotService (Bot) consumes
                         → Stooq CSV API
                  → publishes to "stock-responses" queue
         → StockResponseConsumerService (API) consumes
                  → saves bot message to DB (UserName = "StockBot")
                  → SignalR broadcast to room
```

Both services have their own `ConnectWithRetryAsync` — they retry RabbitMQ connection up to 10 times with 5-second delays (important at Docker startup).

**Dependency injection is composed via layer extension methods:**
- `services.AddApplication()` — registers MediatR handlers and FluentValidation from the Application assembly
- `services.AddInfrastructure(configuration)` — registers EF Core (PostgreSQL via Npgsql), ASP.NET Identity, RabbitMQ publisher, and repository implementations

**Schema and seeding** happen at startup via `EnsureCreatedAsync()` (not EF migrations). A default "General" room is seeded if no rooms exist.

`Program.cs` contains `public partial class Program { }` to expose the app host to `WebApplicationFactory` in integration tests.

## Key Conventions

### MediatR command/query layout
Each feature follows a consistent folder structure under `Application/{Feature}/`:
- `Commands/FooCommand.cs` + `Commands/FooHandler.cs`
- `Queries/BarQuery.cs` + `Queries/BarHandler.cs`
- `Dtos/` for return types

### Stock command rules
- `/stock=XXX` messages sent via the hub are **not** saved to the DB — they go straight to RabbitMQ
- Bot responses **are** saved as regular `ChatMessage` entities with `UserName = "StockBot"`
- Message history always returns only the last 50 messages ordered ascending by `CreatedAt`

### Repository pattern
- Interfaces live in `Domain/Interfaces/` (e.g., `IChatMessageRepository`)
- Implementations live in `Infrastructure/Persistence/Repositories/`
- Repositories are registered as `Scoped`; `IRabbitMqPublisher` is `Singleton` (lazy connection + `SemaphoreSlim`)

### Authentication
- Cookie-based auth via ASP.NET Identity
- The cookie options in `Program.cs` are configured to return HTTP 401/403 instead of redirecting — do not remove this when modifying auth
- Password policy: no digit/uppercase/symbol required, minimum length 6
- `ApplicationUser` (in `Infrastructure/Entities/`) extends `IdentityUser`; it is not in the Domain layer

### Stooq CSV format
`StooqClient` parses column index 6 (Close) from the Stooq CSV response. A `null` or `<= 0` close value is treated as "not available" — the bot publishes an error message to the room instead of failing silently.

### Testing conventions
- **Unit tests** (`FinancialChatRoom.Tests`): NSubstitute for mocks, FluentAssertions for assertions, no infrastructure dependencies
- **Integration tests** (`FinancialChatRoom.IntegrationTests`): Testcontainers spins up real `postgres:16-alpine` and `rabbitmq:3-management-alpine` containers via `IntegrationTestFixture : IAsyncLifetime`, shared with `IClassFixture<IntegrationTestFixture>`
- `StooqClient.ParseClose` is `public static` specifically to enable direct unit testing without HTTP

### Primary constructor injection
All handlers and services use C# 12 primary constructors (e.g., `public class Foo(IBar bar) : IRequestHandler<…>`). Follow this style when adding new handlers or services.
