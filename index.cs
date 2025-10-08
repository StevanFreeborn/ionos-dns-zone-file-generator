#:property EnableConfigurationBindingGenerator=true

#:package Microsoft.Extensions.Hosting@10.0.0-rc.1.25451.107
#:package Microsoft.Extensions.Http@10.0.0-rc.1.25451.107

using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

await Host.CreateDefaultBuilder(args)
  .ConfigureLogging(c => c.ClearProviders())
  .ConfigureServices((ctx, svcs) =>
  {
    svcs.Configure<IonosOptions>(ctx.Configuration.GetSection(nameof(IonosOptions)));
    svcs.AddHttpClient<IonosApi>();
    svcs.AddHostedService<Generator>();
  })
  .Build()
  .StartAsync();

internal class Generator(IConfiguration config, IonosApi ionos) : IHostedService
{
  private readonly IConfiguration _config = config;
  private readonly IonosApi _ionos = ionos;

  public async Task StartAsync(CancellationToken cancellationToken)
  {
    var domain = _config.GetValue<string>("domain");
    var outputPath = _config.GetValue<string>("output");

    if (domain is null)
    {
      throw new InvalidOperationException("You must provide domain");
    }

    if (outputPath is null)
    {
      throw new InvalidOperationException("You must provide output path");
    }

    if (File.Exists(outputPath))
    {
      throw new InvalidOperationException("Output file already exists");
    }

    Console.WriteLine($"Generating zone file for {domain} to {outputPath}");
    var dnsZone = await _ionos.GetDnsZoneByDomainAsync(domain);

    Console.WriteLine($"Retrieving DNS zone for {domain}");
    var zoneFile = ZoneFile.From(dnsZone);

    Console.WriteLine($"Writing zone file to {outputPath}");
    await File.WriteAllTextAsync(outputPath, zoneFile.ToString(), cancellationToken);

    Console.WriteLine("Done");
  }

  public Task StopAsync(CancellationToken cancellationToken)
  {
    return Task.CompletedTask;
  }
}

class ZoneFile
{
  private readonly StringBuilder _builder = new();

  private ZoneFile() { }

  public static ZoneFile From(DnsZoneWithRecords zone)
  {
    var file = new ZoneFile();

    file.AddHeader(zone);
    file.AddRecords(zone);

    return file;
  }

  public void AddLine(string? line = null) => _builder.AppendLine(line);

  public override string ToString() => _builder.ToString();

  private void AddHeader(DnsZoneWithRecords zone)
  {
    AddLine($"; Zone file for {zone.Name}");
    AddLine($"; Generated on {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
    AddLine($"; Original Zone ID: {zone.Id}");
    AddLine();
    AddLine($"$ORIGIN {zone.Name}.");
    AddLine();
  }

  private void AddRecords(DnsZoneWithRecords zone)
  {
    var currentType = "";

    foreach (var record in zone.Records.OrderBy(r => r.Type).ThenBy(r => r.Name))
    {
      if (record.Disabled)
      {
        AddLine($"; Skipped disabled record: {record.Name} {record.Type}");
        continue;
      }

      if (currentType.Equals(record.Type, StringComparison.OrdinalIgnoreCase) is false)
      {
        currentType = record.Type;
        AddLine();
        AddLine($"; {currentType} Records");
      }

      var recordName = FormatRecordName(record.Name, zone.Name);
      var zoneEntry = FormatZoneEntry(recordName, record);
      AddLine(zoneEntry);
    }
  }

  private static string FormatRecordName(string recordName, string zoneName)
  {
    if (recordName.Equals(zoneName, StringComparison.OrdinalIgnoreCase))
    {
      return "@";
    }

    if (recordName.EndsWith($".{zoneName}", StringComparison.OrdinalIgnoreCase))
    {
      return recordName[..(recordName.Length - zoneName.Length - 1)];
    }

    return recordName;
  }

  private static string FormatZoneEntry(string recordName, DnsRecord record)
  {
    var content = record.Content;

    switch (record.Type.ToUpper())
    {
      case "MX":
        var priority = record.Priority ?? 10;
        content = $"{priority} {record.Content}";
        break;
      case "TXT":
        if (content.StartsWith('"') is false)
        {
          content = $"\"{content}\"";
        }
        break;
      case "SRV":
        if (record.Priority.HasValue)
        {
          content = $"{record.Priority} {content}";
        }
        break;
      case "CNAME":
      case "NS":
      case "PTR":
        if (content.EndsWith('.') is false && content.Contains('.'))
        {
          content = $"{content}.";
        }
        break;
    }

    return $"{recordName,-60} {record.Ttl,-8} IN {record.Type,-8} {content}";
  }
}

class IonosApi
{
  private const string ApiKeyHeader = "x-api-key";
  private readonly HttpClient _client;

  public IonosApi(HttpClient client, IOptions<IonosOptions> options)
  {
    _client = client;
    _client.BaseAddress = new Uri("https://api.hosting.ionos.com");
    _client.DefaultRequestHeaders.Add(ApiKeyHeader, options.Value.ApiKey);

    var assembly = Assembly.GetExecutingAssembly().GetName();
    _client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue(assembly.Name!, assembly.Version?.Major.ToString()));
  }

  private async Task<string> GetDnsZoneIdByDomainAsync(string domain)
  {
    var zones = await _client.GetFromJsonAsync("/dns/v1/zones", JsonContext.Default.ListDnsZone);

    if (zones is null)
    {
      throw new ApplicationException("Failed to retrieve dns zones");
    }

    foreach (var zone in zones)
    {
      if (zone is not null && zone.Name.Equals(domain, StringComparison.OrdinalIgnoreCase))
      {
        return zone.Id;
      }
    }

    throw new ApplicationException("Unable to find zone id for domain");
  }

  private async Task<DnsZoneWithRecords> GetDnsZoneWithRecordsByIdAsync(string id)
  {
    var dnsZoneWithRecords = await _client.GetFromJsonAsync($"/dns/v1/zones/{id}", JsonContext.Default.DnsZoneWithRecords);

    if (dnsZoneWithRecords is null)
    {
      throw new ApplicationException("Failed to retrieve dns zone with records");
    }

    return dnsZoneWithRecords;
  }

  public async Task<DnsZoneWithRecords> GetDnsZoneByDomainAsync(string domain)
  {
    var zoneId = await GetDnsZoneIdByDomainAsync(domain);
    return await GetDnsZoneWithRecordsByIdAsync(zoneId);
  }
}

class IonosOptions
{
  public string PublicPrefix { get; set; } = string.Empty;
  public string Secret { get; set; } = string.Empty;
  public string ApiKey => $"{PublicPrefix}.{Secret}";
}

record DnsZone
{
  [JsonPropertyName("name")]
  public string Name { get; init; } = string.Empty;

  [JsonPropertyName("id")]
  public string Id { get; init; } = string.Empty;

  [JsonPropertyName("type")]
  public string Type { get; init; } = string.Empty;
}

record DnsZoneWithRecords : DnsZone
{
  [JsonPropertyName("records")]
  public List<DnsRecord> Records { get; init; } = [];
}

record DnsRecord
{
  [JsonPropertyName("name")]
  public string Name { get; init; } = string.Empty;

  [JsonPropertyName("rootName")]
  public string RootName { get; init; } = string.Empty;

  [JsonPropertyName("type")]
  public string Type { get; init; } = string.Empty;

  [JsonPropertyName("content")]
  public string Content { get; init; } = string.Empty;

  [JsonPropertyName("ttl")]
  public int Ttl { get; init; }

  [JsonPropertyName("disabled")]
  public bool Disabled { get; init; }

  [JsonPropertyName("priority")]
  public int? Priority { get; init; }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(List<DnsRecord>))]
[JsonSerializable(typeof(DnsRecord))]
[JsonSerializable(typeof(DnsZone))]
[JsonSerializable(typeof(List<DnsZone>))]
[JsonSerializable(typeof(DnsZoneWithRecords))]
partial class JsonContext : JsonSerializerContext
{
}