using Microsoft.AspNetCore.Mvc;

using RabbitMQ.Client;

namespace Aspire.RabbitMQSample.ClientApp.Controllers;

[Route("[controller]")]
[ApiController]
public class DirectController(
	IConnection connection) : ControllerBase
{
	[HttpPost("first")]
	public ValueTask DirectFirstAsync(
		[FromBody] string message = "direct-first")
		=> connection.PublishAsync(
			exchange: "amq.direct",
			routingKey: "amqp.direct.routingKey.first",
			message: message,
			cancellationToken: HttpContext.RequestAborted);

	[HttpPost("second")]
	public ValueTask DirectSecondAsync(
		[FromBody] string message = "direct-second")
		=> connection.PublishAsync(
			exchange: "amq.direct",
			routingKey: "amqp.direct.routingKey.second",
			message: message,
			cancellationToken: HttpContext.RequestAborted);
}
