# Control Plan & PFMEA Digitalization

![.NET](https://img.shields.io/badge/.NET-9.0-512BD4?style=flat-square&logo=dotnet)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4?style=flat-square)
![SQL Server](https://img.shields.io/badge/SQL%20Server-Dapper-CC2927?style=flat-square&logo=microsoftsqlserver)

A digital **Control Plan (CP) & Process Failure Mode and Effects Analysis (PFMEA)** engineering platform built with ASP.NET Core 9 and Dapper. Replaces static risk spreadsheets with a centralized, auditable quality engineering system featuring automated RPN/AP calculation and Excel export.

## Key Features

- **PFMEA Header & Detail Management:** Structured authoring and versioning of process steps, failure modes, effects, causes, and current controls (`PfmeaController`).
- **Automated Risk Calculation Engine:** Computes Severity, Occurrence, Detection, and Risk Priority Metrics automatically via `PfmeaCalculator`.
- **Excel Export & Integration:** Generates formatted PFMEA / Control Plan workbooks using `ClosedXML`.
- **High-Performance Data Layer:** Fast, parameterized SQL queries powered by `Dapper`.
- **Secure Authentication & Logging:** BCrypt password hashing (`BCrypt.Net-Next`) with `Serilog` observability.

## Tech Stack

| Layer | Technology |
| :--- | :--- |
| **Backend** | ASP.NET Core 9.0 MVC (C#) |
| **Data Access** | Dapper, SQL Server |
| **Excel Export** | ClosedXML |
| **Security & Logging** | BCrypt.Net-Next, Serilog |
| **Frontend** | Razor Views, Bootstrap, JavaScript |

## Getting Started

### Prerequisites
- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- SQL Server instance

### Configuration
Configure the SQL Server connection string via `dotnet user-secrets` or `appsettings.json`:

```bash
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=YOUR_SERVER;Database=CpPfmea_DB;User ID=YOUR_USER;Password=YOUR_PASS;Encrypt=True;TrustServerCertificate=True;"
```

### Run Locally

```bash
dotnet restore
dotnet run
```

## Author

**Bhakti Pradana** — Full-Stack Software Engineer
