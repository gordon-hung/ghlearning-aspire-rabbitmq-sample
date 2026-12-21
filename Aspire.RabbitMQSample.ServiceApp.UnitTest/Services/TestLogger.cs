using Microsoft.Extensions.Logging;

namespace Aspire.RabbitMQSample.ServiceApp.UnitTest.Services;

internal interface ITestLogMessages
{
	List<string> Messages { get; }
}

internal sealed class TestLogger<T> : ILogger<T>, ITestLogMessages
{
	public List<string> Messages { get; } = [];

	public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

	public bool IsEnabled(LogLevel logLevel) => true;

	public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
		=> Messages.Add(formatter(state, exception));
}
