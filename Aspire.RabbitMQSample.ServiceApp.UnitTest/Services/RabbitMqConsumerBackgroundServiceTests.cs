using System.Text;
using System.Text.Json;

using Aspire.RabbitMQSample.ServiceApp.Services;

using Microsoft.Extensions.Configuration;

using NSubstitute;

using RabbitMQ.Client;

namespace Aspire.RabbitMQSample.ServiceApp.UnitTest.Services;

public class RabbitMqConsumerBackgroundServiceTests
{
	private readonly IConnection _connection = Substitute.For<IConnection>();
	private readonly IChannel _channel = Substitute.For<IChannel>();
	private readonly TaskCompletionSource<IAsyncBasicConsumer> _consumer = new(TaskCreationOptions.RunContinuationsAsynchronously);

	public RabbitMqConsumerBackgroundServiceTests()
	{
		_connection.CreateChannelAsync(Arg.Any<CreateChannelOptions?>(), Arg.Any<CancellationToken>()).Returns(_channel);
		_channel.BasicConsumeAsync(
				Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<bool>(),
				Arg.Any<IDictionary<string, object?>?>(), Arg.Any<IAsyncBasicConsumer>(), Arg.Any<CancellationToken>())
			.Returns(ci =>
			{
				_consumer.TrySetResult(ci.ArgAt<IAsyncBasicConsumer>(6));
				return "consumer-tag";
			});
	}

	public static TheoryData<string, string, string, string> Bindings => new()
	{
		{ nameof(RabbitMqDirectFirstBackgroundService), "amq.direct", "amqp.direct.queue", "amqp.direct.routingKey.first" },
		{ nameof(RabbitMqDirectSecondBackgroundService), "amq.direct", "amqp.direct.queue", "amqp.direct.routingKey.second" },
		{ nameof(RabbitMqFanoutFirstBackgroundService), "amq.fanout", "amqp.fanout.queue.first", "" },
		{ nameof(RabbitMqFanoutSecondBackgroundService), "amq.fanout", "amqp.fanout.queue.second", "" },
		{ nameof(RabbitMqTopicFirstBackgroundService), "amq.topic", "amqp.topic.queue.first", "amqp.topic.routingkey.*" },
		{ nameof(RabbitMqTopicSecondBackgroundService), "amq.topic", "amqp.topic.queue.second", "amqp.topic.routingkey.*" },
		{ nameof(RabbitMqTopicOtherBackgroundService), "amq.topic", "amqp.topic.queue.other", "amqp.topic.other.*" },
	};

	[Theory]
	[MemberData(nameof(Bindings))]
	public async Task Consumer_DeclaresBindsConsumesAndLogs(string serviceName, string exchange, string queue, string routingKey)
	{
		var (service, logger) = Create(serviceName);

		await service.StartAsync(CancellationToken.None);
		var consumer = await _consumer.Task.WaitAsync(TimeSpan.FromSeconds(10));
		await DeliverAsync(consumer, exchange, routingKey, "hello");
		await service.StopAsync(CancellationToken.None);

		await _channel.Received(1).QueueDeclareAsync(queue, Arg.Is(false), Arg.Is(false), Arg.Is(false), Arg.Any<IDictionary<string, object?>?>(), Arg.Any<bool>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
		await _channel.Received(1).QueueBindAsync(queue, exchange, routingKey, null, Arg.Any<bool>(), Arg.Any<CancellationToken>());
		await _channel.Received(1).BasicConsumeAsync(queue, Arg.Is(true), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<bool>(), Arg.Any<IDictionary<string, object?>?>(), Arg.Any<IAsyncBasicConsumer>(), Arg.Any<CancellationToken>());
		Assert.Contains(_channel.ReceivedCalls(), c => c.GetMethodInfo().Name == nameof(IChannel.CloseAsync));

		using var log = JsonDocument.Parse(Assert.Single(logger.Messages));
		Assert.Equal(exchange, log.RootElement.GetProperty("Exchange").GetString());
		Assert.Equal(routingKey, log.RootElement.GetProperty("RoutingKey").GetString());
		Assert.Equal("hello", log.RootElement.GetProperty("Message").GetProperty("Message").GetString());
		Assert.False(log.RootElement.TryGetProperty("Headers", out _));
	}

	[Theory]
	[InlineData("all")]
	[InlineData("any")]
	public async Task HeadersConsumer_BindsWithMatchArgumentsAndLogsHeaders(string match)
	{
		var configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(new Dictionary<string, string?> { ["RABBITMQ_TOKEN"] = "secret-token" })
			.Build();
		var (service, logger) = match == "all"
			? Wrap<RabbitMqHeadersAllBackgroundService>(l => new RabbitMqHeadersAllBackgroundService(l, configuration, _connection))
			: Wrap<RabbitMqHeadersAnyBackgroundService>(l => new RabbitMqHeadersAnyBackgroundService(l, configuration, _connection));

		await service.StartAsync(CancellationToken.None);
		var consumer = await _consumer.Task.WaitAsync(TimeSpan.FromSeconds(10));
		await DeliverAsync(consumer, "amq.headers", "", "with-headers", new Dictionary<string, object?> { ["event"] = Encoding.UTF8.GetBytes(match) });
		await service.StopAsync(CancellationToken.None);

		await _channel.Received(1).QueueBindAsync(
			$"amqp.headers.queue.{match}",
			"amq.headers",
			string.Empty,
			Arg.Is<IDictionary<string, object?>?>(a => a != null
				&& (string)a["x-match"]! == match
				&& (string)a["event"]! == match
				&& (string)a["token"]! == "secret-token"),
			Arg.Any<bool>(),
			Arg.Any<CancellationToken>());

		using var log = JsonDocument.Parse(Assert.Single(logger.Messages));
		Assert.True(log.RootElement.GetProperty("Headers").TryGetProperty("event", out _));
		Assert.Equal("with-headers", log.RootElement.GetProperty("Message").GetProperty("Message").GetString());
	}

	private (Microsoft.Extensions.Hosting.BackgroundService Service, ITestLogMessages Logger) Create(string serviceName) => serviceName switch
	{
		nameof(RabbitMqDirectFirstBackgroundService) => Wrap<RabbitMqDirectFirstBackgroundService>(l => new RabbitMqDirectFirstBackgroundService(l, _connection)),
		nameof(RabbitMqDirectSecondBackgroundService) => Wrap<RabbitMqDirectSecondBackgroundService>(l => new RabbitMqDirectSecondBackgroundService(l, _connection)),
		nameof(RabbitMqFanoutFirstBackgroundService) => Wrap<RabbitMqFanoutFirstBackgroundService>(l => new RabbitMqFanoutFirstBackgroundService(l, _connection)),
		nameof(RabbitMqFanoutSecondBackgroundService) => Wrap<RabbitMqFanoutSecondBackgroundService>(l => new RabbitMqFanoutSecondBackgroundService(l, _connection)),
		nameof(RabbitMqTopicFirstBackgroundService) => Wrap<RabbitMqTopicFirstBackgroundService>(l => new RabbitMqTopicFirstBackgroundService(l, _connection)),
		nameof(RabbitMqTopicSecondBackgroundService) => Wrap<RabbitMqTopicSecondBackgroundService>(l => new RabbitMqTopicSecondBackgroundService(l, _connection)),
		_ => Wrap<RabbitMqTopicOtherBackgroundService>(l => new RabbitMqTopicOtherBackgroundService(l, _connection)),
	};

	private static (Microsoft.Extensions.Hosting.BackgroundService, ITestLogMessages) Wrap<T>(Func<TestLogger<T>, T> factory)
		where T : Microsoft.Extensions.Hosting.BackgroundService
	{
		var logger = new TestLogger<T>();
		return (factory(logger), logger);
	}

	private static Task DeliverAsync(IAsyncBasicConsumer consumer, string exchange, string routingKey, string message, IDictionary<string, object?>? headers = null)
	{
		var body = JsonSerializer.SerializeToUtf8Bytes(new { LogAt = "2024-01-01 00:00:00Z", Message = message });
		return consumer.HandleBasicDeliverAsync("consumer-tag", 1, false, exchange, routingKey, new BasicProperties { Headers = headers }, body);
	}
}
