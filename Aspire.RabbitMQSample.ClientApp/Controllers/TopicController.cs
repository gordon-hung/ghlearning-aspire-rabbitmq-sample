using Microsoft.AspNetCore.Mvc;

using RabbitMQ.Client;

namespace Aspire.RabbitMQSample.ClientApp.Controllers;

[Route("[controller]")]
[ApiController]
public class TopicController(
	IConnection connection) : ControllerBase
{
	[HttpPost("first")]
	public ValueTask TopicFirstAsync(
		[FromBody] string message = "topic-first")
		=> connection.PublishAsync(
			exchange: "amq.topic",
			routingKey: "amqp.topic.routingkey.first",
			message: message,
			cancellationToken: HttpContext.RequestAborted);

	[HttpPost("second")]
	public ValueTask TopicSecondAsync(
		[FromBody] string message = "topic-second")
		=> connection.PublishAsync(
			exchange: "amq.topic",
			routingKey: "amqp.topic.routingkey.second",
			message: message,
			cancellationToken: HttpContext.RequestAborted);

	[HttpPost("other")]
	public ValueTask TopicOtherAsync(
		[FromBody] string message = "topic-other")
		=> connection.PublishAsync(
			exchange: "amq.topic",
			routingKey: "amqp.topic.other.other",
			message: message,
			cancellationToken: HttpContext.RequestAborted);
}
