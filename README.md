# Enterprise CRM

Multi-tenant deal pipeline with ASP.NET Core, EF Core, React and SQL Server support.

```mermaid
flowchart LR
A["Workspace key"] --> B["Tenant-scoped query"] --> C["Optimistic transition"] --> D["Atomic audit entry"]
```

## Run and verify

With .NET 10 set Tenants__sample and Tenants__second to distinct random values of at least 24 characters. Run `dotnet run --no-launch-profile --urls http://127.0.0.1:5098`. Open the URL and enter a workspace key. React loads from esm.sh. Add a deal and close it as won or lost. A stale version returns 409. GET /history reports tenant-scoped transitions.

SQLite is the local default. Set CRM_SQLSERVER to a dedicated empty SQL Server database for initial schema creation. The Bicep example targets an existing Linux App Service plan and provisions settings only. Use managed secrets and reviewed schema migrations for production. The lab uses workspace keys without per-person identity. The smoke test launches the compiled service against temporary SQLite and checks isolation, history and stale writes.

```sh
dotnet build && python test_crm.py
```

## Local measurements

| Scenario | p50 ms | p95 ms | p99 ms |
|---|---:|---:|---:|
| GET /deals | 1.9143 | 6.7096 | 19.788 |

Run `python benchmarks/http_load.py --port 5098` against the local service. The script warms up with 16 requests, runs 240 validated loopback requests with eight clients and measures 2393.9 requests/s in this run. The [sample log](benchmarks/local.json) records one local run with synthetic data. These numbers describe the measured workload only. Production capacity depends on traffic patterns, external calls and deployment resources.
