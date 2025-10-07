#:package Microsoft.Extensions.Hosting@10.0.0-rc.1.25451.107

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

await Host.CreateDefaultBuilder(args)
  .ConfigureLogging(c => c.ClearProviders())
  .ConfigureServices((_, svcs) => svcs.AddHostedService<Generator>())
  .Build()
  .StartAsync();

internal class Generator : IHostedService
{
  public Task StartAsync(CancellationToken cancellationToken)
  {
    return Task.CompletedTask;
  }

  public Task StopAsync(CancellationToken cancellationToken)
  {
    return Task.CompletedTask;
  }
}