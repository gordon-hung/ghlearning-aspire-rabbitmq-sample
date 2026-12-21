using System.Text.Json;

using Microsoft.AspNetCore.Hosting;

using NSubstitute;

using Aspire.RabbitMQSample.ServiceApp.Controllers;

namespace Aspire.RabbitMQSample.ServiceApp.UnitTest.Controllers;

public class InfoControllerTests
{
	[Fact]
	public async Task GetAsync_ReturnsHostAndEnvironmentInformation()
	{
		var environment = Substitute.For<IWebHostEnvironment>();
		environment.EnvironmentName.Returns("UnitTest");

		var result = await new InfoController().GetAsync(environment);

		var data = JsonSerializer.SerializeToElement(result).GetProperty("Data");
		Assert.Equal("UnitTest", data.GetProperty("Environment").GetString());
		Assert.Equal(Environment.MachineName, data.GetProperty("MachineName").GetString());
		Assert.Equal(System.Net.Dns.GetHostName(), data.GetProperty("HostName").GetString());
		Assert.Equal(Environment.ProcessorCount, data.GetProperty("ProcessCount").GetInt32());
		Assert.False(string.IsNullOrEmpty(data.GetProperty("OsVersion").GetString()));
	}
}
