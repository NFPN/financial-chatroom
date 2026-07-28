# FinancialChatRoom.Bot

A standalone .NET Worker Service. Has no HTTP endpoints and no direct database access — it communicates entirely through RabbitMQ and the Stooq HTTP API.

## Processing Loop

```mermaid
flowchart TD
    Start(["Service starts"])
    Connect["ConnectWithRetryAsync\n(up to 10 × 5s)"]
    Listen["Consume stock-commands queue\nprefetchCount = 1"]
    Receive["Receive StockCommandMessage\n{ RoomId, UserName, StockCode }"]
    Fetch["StooqClient.GetCloseAsync\n→ CSV HTTP GET"]
    Parse{{"close > 0 ?"}}
    FormatOK["Format:\n'AAPL.US quote is $186.19 per share'"]
    FormatNA["Format:\n'AAPL.US quote is not available'"]
    Publish["Publish StockResponseMessage\nto stock-responses queue"]
    Ack["BasicAck"]
    Err["Catch exception\n→ publish error message to room\n→ BasicNack (no requeue)"]

    Start --> Connect --> Listen --> Receive
    Receive --> Fetch --> Parse
    Parse -- yes --> FormatOK --> Publish --> Ack --> Listen
    Parse -- no --> FormatNA --> Publish --> Ack --> Listen
    Fetch -- exception --> Err --> Listen
```

## Stooq CSV Format

URL: `https://stooq.com/q/l/?s={code}&f=sd2t2ohlcv&h&e=csv`

```
Symbol,Date,Time,Open,High,Low,Close,Volume
AAPL.US,2024-01-15,22:00:00,185.00,187.50,184.20,186.19,55000000
```

`StooqClient` parses column index **6** (Close). A value of `N/D` or `<= 0` is treated as unavailable.

## Error Handling

All exceptions inside `HandleCommandAsync` are caught. The bot always tries to publish an error message back to the room before nacking the message, so users always get feedback even on API failures.

## Configuration

RabbitMQ connection is read from `appsettings.json` under the `RabbitMQ` section (Host, Port, Username, Password) — same shape as the API project.
