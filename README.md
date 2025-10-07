# Ionos DNS Zone File Generator

This repository contains a C# program that generates a DNS zone file for an Ionos (formerly 1&1) domain. This file can then be used to migrate DNS records from Ionos to another DNS provider.

## Prerequisites

- .NET 10 SDK or later
- An Ionos account with access to the DNS settings of your domain via the Ionos API.

## Usage

1. Clone the repository:
   
```pwsh
git clone <repository_url>
```

2. Navigate to the project directory:
   
```pwsh
cwd ionos-dns-zone-file-generator
```

3. Copy the `appsettings.Example.json` file to `appsettings.json` and fill in your Ionos API credentials:
   
```json
{
  "Ionos": {
    "PublicPrefix": "PublicPrefix",
    "Secret": "Secret"
  },
}
```

4. Run the program with the domain name as an argument:
   
```pwsh
dotnet index.cs <your-domain.com>
```
