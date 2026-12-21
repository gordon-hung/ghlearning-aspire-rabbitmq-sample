using Microsoft.AspNetCore.Mvc;

using RabbitMQ.Client;

namespace Aspire.RabbitMQSample.ClientApp.Controllers;

[Route("[controller]")]
[ApiController]
public class FanoutController(
	IConnection connection) : ControllerBase
{
	[HttpPost]
	public ValueTask FanoutAsync(
		[FromBody] string message = "fanout")
		=> connection.PublishAsync(
			exchange: "amq.fanout",
			routingKey: string.Empty,
			message: message,
			cancellationToken: HttpContext.RequestAborted);
}
