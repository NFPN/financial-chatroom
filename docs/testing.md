# Testing

Two test projects with different scopes and dependencies.

## Test Layers

```mermaid
graph TD
    subgraph Unit["FinancialChatRoom.Tests (unit)"]
        UH["Handler tests\n(Chat, Stock, Auth)"]
        US["StooqClient parse tests"]
    end

    subgraph Integration["FinancialChatRoom.IntegrationTests"]
        IT["End-to-end SignalR + DB tests"]
        IAF["ChatRoomWebApplicationFactory\n(WebApplicationFactory)"]
        IFX["IntegrationTestFixture\n(IAsyncLifetime)"]
        TC["Testcontainers\nPostgreSQL + RabbitMQ"]
    end

    UH -- "NSubstitute mocks" --> Interfaces["Domain Interfaces"]
    IT --> IAF --> IFX --> TC
```

## Unit Tests (`FinancialChatRoom.Tests`)

- **Tools:** xUnit + NSubstitute + FluentAssertions
- **Dependencies:** Domain, Application, Infrastructure, Bot — no running services needed
- **Pattern:** Substitute the repository/publisher interface, call the handler directly, assert on the result and substitute calls

```csharp
// Example
var repository = Substitute.For<IChatMessageRepository>();
var handler = new SendMessageHandler(repository);
var result = await handler.Handle(new SendMessageCommand(roomId, "alice", "Hello!"), default);
result.UserName.Should().Be("alice");
await repository.Received(1).AddAsync(Arg.Is<ChatMessage>(m => m.UserName == "alice"), Arg.Any<CancellationToken>());
```

- `StooqClient.ParseClose` is `public static` so it can be tested without an HTTP dependency.

## Integration Tests (`FinancialChatRoom.IntegrationTests`)

- **Tools:** xUnit + FluentAssertions + Testcontainers + `Microsoft.AspNetCore.Mvc.Testing` + `SignalR.Client`
- **Infrastructure:** `IntegrationTestFixture` starts real `postgres:16-alpine` and `rabbitmq:3-management-alpine` containers in parallel via `IAsyncLifetime`. Shared across test classes with `IClassFixture<IntegrationTestFixture>`.
- **App wiring:** `ChatRoomWebApplicationFactory` overrides connection strings via in-memory config and replaces `IRabbitMqPublisher` with `SpyRabbitMqPublisher` for assertion purposes. The real `StockResponseConsumerService` is kept alive so end-to-end consumer → SignalR broadcast paths can be tested.
- **SignalR testing:** `ChatRoomWebApplicationFactory` provides `LoginAsync` and `CreateHubConnection` helpers to authenticate and connect over the in-process test server without a real HTTP port.

## Running Tests

```bash
# All tests (requires Docker for integration tests)
dotnet test

# Unit tests only
dotnet test tests/FinancialChatRoom.Tests

# Integration tests only
dotnet test tests/FinancialChatRoom.IntegrationTests

# Single class
dotnet test --filter "FullyQualifiedName~SendMessageHandlerTests"
```
