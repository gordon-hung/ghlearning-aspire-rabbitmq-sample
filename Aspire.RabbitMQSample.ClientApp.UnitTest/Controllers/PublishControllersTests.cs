using System.Text.Json;

using Aspire.RabbitMQSample.ClientApp.Controllers;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

using NSubstitute;

using RabbitMQ.Client;

namespace Aspire.RabbitMQSample.ClientApp.UnitTest.Controllers;

public class PublishControllersTests
{
	private readonly IConnection _connection = Substitute.For<IConnection>();
	private readonly IChannel _channel = Substitute.For<IChannel>();

	public PublishControllersTests()
		=> _connection.CreateChannelAsync(Arg.Any<CreateChannelOptions?>(), Arg.Any<CancellationToken>()).Returns(_channel);

	public static TheoryData<string, string, string, string> Routes => new()
	{
		{ "direct-first", "amq.direct", "amqp.direct.routingKey.first", "m1" },
		{ "direct-second", "amq.direct", "amqp.direct.routingKey.second", "m2" },
		{ "fanout", "amq.fanout", "", "m3" },
		{ "topic-first", "amq.topic", "amqp.topic.routingkey.first", "m4" },
		{ "topic-second", "amq.topic", "amqp.topic.routingkey.second", "m5" },
		{ "topic-other", "amq.topic", "amqp.topic.other.other", "m6" },
	};

	[Theory]
	[MemberData(nameof(Routes))]
	public async Task Publish_SendsJsonBodyToExchangeWithRoutingKey(string route, string exchange, string routingKey, string message)
	{
		await (route switch
		{
			"direct-first" => WithContext(new DirectController(_connection)).DirectFirstAsync(message),
			"direct-second" => WithContext(new DirectController(_connection)).DirectSecondAsync(message),
			"fanout" => WithContext(new FanoutController(_connection)).FanoutAsync(message),
			"topic-first" => WithContext(new TopicController(_connection)).TopicFirstAsync(message),
			"topic-second" => WithContext(new TopicController(_connection)).TopicSecondAsync(message),
			_ => WithContext(new TopicController(_connection)).TopicOtherAsync(message),
		});

		var args = SinglePublishArguments();
		Assert.Equal(exchange, args[0]);
		Assert.Equal(routingKey, args[1]);
		Assert.Equal(false, args[2]);
		Assert.Null(((BasicProperties)args[3]!).Headers);
		AssertBody(args[4]!, message);
		await _channel.Received(1).DisposeAsync();
	}

	[Theory]
	[InlineData("all")]
	[InlineData("any")]
	public async Task Headers_SendsMatchHeadersAndToken(string match)
	{
		var configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(new Dictionary<string, string?> { ["RABBITMQ_TOKEN"] = "secret-token" })
			.Build();
		var sut = WithContext(new HeadersController(configuration, _connection));

		await (match == "all" ? sut.HeadersAllAsync("h") : sut.HeadersAnyAsync("h"));

		var args = SinglePublishArguments();
		Assert.Equal("amq.headers", args[0]);
		Assert.Equal(string.Empty, args[1]);
		var headers = ((BasicProperties)args[3]!).Headers!;
		Assert.Equal(match, headers["x-match"]);
		Assert.Equal(match, headers["event"]);
		Assert.Equal("secret-token", headers["token"]);
		AssertBody(args[4]!, "h");
	}

	private object?[] SinglePublishArguments()
		=> Assert.Single(_channel.ReceivedCalls(), c => c.GetMethodInfo().Name == nameof(IChannel.BasicPublishAsync)).GetArguments();

	private static void AssertBody(object body, string message)
	{
		using var json = JsonDocument.Parse((ReadOnlyMemory<byte>)body);
		Assert.Equal(message, json.RootElement.GetProperty("Message").GetString());
		Assert.True(json.RootElement.TryGetProperty("LogAt", out _));
	}

	private static T WithContext<T>(T controller) where T : ControllerBase
	{
		controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
		return controller;
	}
}
