using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using RabbitMQ.Client;

namespace Aspire.RabbitMQSample.ServiceApp.UnitTest;

public class StartupTests
{
	private readonly IConnection _connection = Substitute.For<IConnection>();
	private readonly IChannel _channel = Substitute.For<IChannel>();

	public StartupTests()
		=> _connection.CreateChannelAsync(Arg.Any<CreateChannelOptions?>(), Arg.Any<CancellationToken>()).Returns(_channel);

	[Fact]
	public async Task Alive_ReturnsHealthy()
	{
		await using var factory = CreateFactory();
		using var client = factory.CreateClient();

		Assert.Equal("Healthy", await client.GetStringAsync("/alive"));
	}

	[Fact]
	public async Task Swagger_DescribesTheEndpoints()
	{
		await using var factory = CreateFactory();
		using var client = factory.CreateClient();

		Assert.Contains("\"/Info\"", await client.GetStringAsync("/swagger/v1/swagger.json"));
	}

	[Fact]
	public async Task Startup_ConsumesEveryQueue()
	{
		// The two direct consumers share one queue.
		string[] expected =
		[
			"amqp.direct.queue",
			"amqp.direct.queue",
			"amqp.fanout.queue.first",
			"amqp.fanout.queue.second",
			"amqp.headers.queue.all",
			"amqp.headers.queue.any",
			"amqp.topic.queue.first",
			"amqp.topic.queue.other",
			"amqp.topic.queue.second",
		];
		await using var factory = CreateFactory();
		using var client = factory.CreateClient();

		var deadline = DateTime.UtcNow.AddSeconds(10);
		while (GetConsumedQueues().Length < expected.Length && DateTime.UtcNow < deadline)
		{
			await Task.Delay(20);
		}

		Assert.Equal(expected, GetConsumedQueues());
	}

	private string[] GetConsumedQueues()
		=> [.. _channel.ReceivedCalls()
			.Where(x => x.GetMethodInfo().Name == nameof(IChannel.BasicConsumeAsync))
			.Select(x => (string)x.GetArguments()[0]!)
			.Order(StringComparer.Ordinal)];

	private IsolatedAppFactory CreateFactory() => new(services => services.AddSingleton(_connection));
}
