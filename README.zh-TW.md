# ghlearning-aspire-rabbitmq-sample

[![.NET](https://github.com/gordon-hung/ghlearning-aspire-rabbitmq-sample/actions/workflows/dotnet.yml/badge.svg)](https://github.com/gordon-hung/ghlearning-aspire-rabbitmq-sample/actions/workflows/dotnet.yml) [![Ask DeepWiki](https://deepwiki.com/badge.svg)](https://deepwiki.com/gordon-hung/ghlearning-aspire-rabbitmq-sample) [![codecov](https://codecov.io/gh/gordon-hung/ghlearning-aspire-rabbitmq-sample/graph/badge.svg)](https://codecov.io/gh/gordon-hung/ghlearning-aspire-rabbitmq-sample)

[English](README.md) | **繁體中文**

這是一個 .NET Aspire 範例，使用 Aspire RabbitMQ 用戶端整合（`Aspire.RabbitMQ.Client`）示範 **RabbitMQ** 的四種 exchange 類型。此整合會註冊 `IConnection`，並自動設定健康檢查、記錄與遙測。Aspire app host 會啟動 RabbitMQ（管理介面在 15672 埠）與兩個服務：負責發佈的 client，以及負責消費的 service。

## 技術堆疊

- .NET 11 / ASP.NET Core Web API
- Aspire 17（`Aspire.Hosting.RabbitMQ`、`Aspire.RabbitMQ.Client`）
- RabbitMQ.Client 7（全非同步的 `IChannel` API）
- xUnit 與 NSubstitute

## Exchange 類型

| Client 端點 | Exchange | Routing key / headers | `ServiceApp` 中的佇列 |
|---|---|---|---|
| `POST /direct/first`、`/direct/second` | `amq.direct` | `amqp.direct.routingKey.first` / `.second` | `amqp.direct.queue`（綁定兩個 key，由兩個 consumer 共用） |
| `POST /fanout` | `amq.fanout` | — | `amqp.fanout.queue.first`、`amqp.fanout.queue.second`（各收到一份） |
| `POST /topic/first`、`/topic/second`、`/topic/other` | `amq.topic` | `amqp.topic.routingkey.first` / `.second`、`amqp.topic.other.other` | `amqp.topic.queue.first` 與 `.second`（`amqp.topic.routingkey.*`）、`amqp.topic.queue.other`（`amqp.topic.other.*`） |
| `POST /headers/all`、`/headers/any` | `amq.headers` | `x-match`、`token`、`event` | `amqp.headers.queue.all`（`x-match: all`）、`amqp.headers.queue.any`（`x-match: any`） |

每個請求的 body 是 JSON 字串。每個 consumer 都會以 JSON 記錄收到的訊息；headers consumer 也會記錄訊息標頭。`token` 標頭來自 `RABBITMQ_TOKEN` 設定，由 app host 的 `token` 參數傳入。

## 專案結構

| 專案 | 職責 |
|---|---|
| `Aspire.RabbitMQSample.AppHost` | Aspire app host。加入 `RabbitMQConnection` broker，並以 `AddDotnetProject` 加入兩個服務。`username`、`password`、`token` 參數來自 `appsettings.json`（本機開發用值）。 |
| `Aspire.RabbitMQSample.ServiceDefaults` | 共用的 Aspire 預設：OpenTelemetry、健康檢查、服務探索與韌性。 |
| `Aspire.RabbitMQSample.ClientApp` | 透過 `RabbitMqPublisher` 以短暫 channel 發佈訊息的 Web API。 |
| `Aspire.RabbitMQSample.ServiceApp` | Consumer 背景服務；皆繼承 `RabbitMqConsumerBackgroundService`，只需宣告 exchange、佇列、routing key 與綁定參數。佇列宣告為 durable：RabbitMQ 4.x 不再允許 transient 的非 exclusive 佇列。 |
| `Aspire.RabbitMQSample.ClientApp.UnitTest` / `ServiceApp.UnitTest` | 以模擬的 `IConnection`、`IChannel` 進行單元測試，不需要 RabbitMQ 伺服器。 |

## 開始使用

前置需求：[.NET 11 SDK](https://dotnet.microsoft.com/download) 與容器執行環境（例如 Docker Desktop）。

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project Aspire.RabbitMQSample.AppHost
```

接著用 `Aspire.RabbitMQSample.ClientApp/Aspire.RabbitMQSample.ClientApp.http` 或 `/swagger` 呼叫 client，並在 Aspire 儀表板查看 `ServiceApp` 記錄，或到 RabbitMQ 管理介面（http://localhost:15672）查看佇列。

## 給 AI 代理

儲存庫慣例與指令請見 [AGENTS.md](AGENTS.md)。
