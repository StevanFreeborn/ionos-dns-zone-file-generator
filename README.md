# Ionos DNS Zone File Generator

This repository contains a C# script that generates a standard DNS zone file from DNS records hosted on Ionos (formerly 1&1). The generated zone file can be used to migrate DNS records from Ionos to another DNS provider.

## Overview

The application retrieves DNS zone information from the Ionos API and generates a properly formatted RFC 1035-compliant DNS zone file. It handles all common DNS record types including A, AAAA, CNAME, MX, NS, SOA, SRV, and TXT records.

## How It Works

The implementation consists of several key components:

### 1. **IonosApi Client**

- Authenticates with the Ionos API using your API credentials
- Retrieves the zone ID for your specified domain
- Fetches complete DNS zone data including all DNS records
- Base URL: `https://api.hosting.ionos.com`

### 2. **Generator Service**

- Orchestrates the zone file generation process
- Validates configuration (domain and output path)
- Ensures the output file doesn't already exist to prevent accidental overwrites
- Coordinates between the API client and zone file formatter

### 3. **ZoneFile Formatter**

- Generates a properly formatted DNS zone file with:
  - Header information (domain name, generation timestamp, zone ID)
  - `$ORIGIN` directive
  - DNS records grouped by type (A, AAAA, CNAME, MX, NS, SOA, SRV, TXT)
- Handles record-specific formatting:
  - **A/AAAA**: Standard formatting with IPv4/IPv6 addresses
  - **CNAME/NS/PTR**: Ensures FQDN notation (trailing dots)
  - **MX**: Includes priority values
  - **SRV**: Includes priority in content
  - **TXT**: Properly quotes text values
- Converts absolute record names to zone-relative notation
- Skips disabled records with explanatory comments
- Sorts records by type, then by name for better organization

### 4. **Configuration**

- Uses Microsoft.Extensions.Configuration for settings management
- Supports command-line arguments for domain and output path
- Stores API credentials in `appsettings.json`

## Prerequisites

- .NET 10 SDK or later (or .NET 9 with compatible versions)
- An Ionos account with API access enabled
- Ionos API credentials (Public Prefix and Secret)

## Configuration

1. Clone the repository:

   ```pwsh
   git clone <repository_url>
   cd ionos-dns-zone-file-generator
   ```

1. Create your `appsettings.json` from the example:

   ```pwsh
   Copy-Item appsettings.Example.json appsettings.json
   ```

1. Edit `appsettings.json` with your Ionos API credentials:

   ```json
   {
     "IonosOptions": {
       "PublicPrefix": "your-public-prefix",
       "Secret": "your-secret-key"
     }
   }
   ```

**To obtain your Ionos API credentials:**

- Log into your Ionos account
- Navigate to the API settings section
- Generate or retrieve your API key (Public Prefix and Secret)

## Usage

Run the script with the required parameters:

```pwsh
dotnet index.cs --domain your-domain.com --output path/to/output.zone
```

**Parameters:**

- `--domain`: The domain name to export (e.g., `example.com`)
- `--output`: The file path where the zone file will be created

**Example:**

```pwsh
dotnet index.cs --domain stevanfreeborn.com --output stevanfreeborn.zone
```

## Output Format

The generated zone file follows standard DNS zone file format (RFC 1035):

```text
; Zone file for example.com
; Generated on 2025-10-08 14:30:00 UTC
; Original Zone ID: abc123

$ORIGIN example.com.

; A Records
@                                                            3600     IN A        192.0.2.1
www                                                          3600     IN A        192.0.2.2

; CNAME Records
mail                                                         3600     IN CNAME    example.com.

; MX Records
@                                                            3600     IN MX       10 mail.example.com.
```

## Important Notes

### ⚠️ NS and SOA Records

**The generated zone file includes existing NS (Name Server) and SOA (Start of Authority) records from your Ionos DNS zone.**

When migrating to another DNS provider:

- **NS Records**: Your new DNS provider will typically assign their own name servers. You may need to remove or replace the Ionos NS records before importing.
- **SOA Record**: Most DNS providers will generate their own SOA record with their specific parameters. The imported SOA record from Ionos may be overwritten or you may need to remove it manually.

**Recommendation**: Before importing the zone file to your new DNS provider, review their documentation on how NS and SOA records are handled during zone file imports. Some providers automatically handle these, while others may require manual intervention.

### Other Considerations

- **Disabled Records**: The script automatically skips any disabled DNS records and adds comments noting their exclusion
- **File Overwrite Protection**: The script will not overwrite existing output files
- **Record Formatting**: All records are formatted according to DNS standards with proper FQDN notation where required
- **API Rate Limits**: Be aware of Ionos API rate limits if processing multiple domains

## Error Handling

The application will throw exceptions in the following scenarios:

- Missing or invalid domain parameter
- Missing or invalid output path parameter
- Output file already exists
- API authentication failure
- Zone ID not found for the specified domain
- API request failures

## License

See the LICENSE.md file for details
