using System.Net.Http.Json;

using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using RabbitMQ.Client;

namespace Aspire.RabbitMQSample.ClientApp.UnitTest;

public class StartupTests
{
	private readonly IConnection _connection = Substitute.For<IConnection>();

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

		Assert.Contains("\"/Fanout\"", await client.GetStringAsync("/swagger/v1/swagger.json"));
	}

	[Fact]
	public async Task Fanout_UsesTheRegisteredConnection()
	{
		var channel = Substitute.For<IChannel>();
		_connection.CreateChannelAsync(Arg.Any<CreateChannelOptions?>(), Arg.Any<CancellationToken>()).Returns(channel);
		await using var factory = CreateFactory();
		using var client = factory.CreateClient();

		using var response = await client.PostAsJsonAsync("/fanout", "hello");

		response.EnsureSuccessStatusCode();
		var publish = Assert.Single(channel.ReceivedCalls(), x => x.GetMethodInfo().Name == nameof(IChannel.BasicPublishAsync));
		Assert.Equal("amq.fanout", publish.GetArguments()[0]);
	}

	private IsolatedAppFactory CreateFactory() => new(services => services.AddSingleton(_connection));
}
