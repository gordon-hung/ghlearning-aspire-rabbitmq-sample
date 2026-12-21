using Microsoft.AspNetCore.Mvc;

using RabbitMQ.Client;

namespace Aspire.RabbitMQSample.ClientApp.Controllers;

[Route("[controller]")]
[ApiController]
public class HeadersController(
	IConfiguration configuration,
	IConnection connection) : ControllerBase
{
	[HttpPost("all")]
	public ValueTask HeadersAllAsync(
		[FromBody] string message = "headers-all")
		=> PublishAsync("all", message);

	[HttpPost("any")]
	public ValueTask HeadersAnyAsync(
		[FromBody] string message = "headers-any")
		=> PublishAsync("any", message);

	private ValueTask PublishAsync(string match, string message)
		=> connection.PublishAsync(
			exchange: "amq.headers",
			routingKey: string.Empty,
			message: message,
			headers: new Dictionary<string, object?>
			{
				{ "x-match", match }, // x-match: "all" or "any"
				{ "token", configuration.GetValue("RABBITMQ_TOKEN", "qwerASDFzxcv") },
				{ "event", match }
			},
			cancellationToken: HttpContext.RequestAborted);
}
