# EDW Azure Pipeline (.NET Framework 4.8)

Console ETL for Enterprise Data Warehouse on Azure:
- JSONL → Parquet (via Parquet.Net)
- Upload to Azure Blob
- Load dim/fact tables into Azure SQL (SqlBulkCopy)

## Build
1) Open `EdwAzurePipeline.sln` in **Visual Studio 2022**.
2) Ensure you have **.NET Framework 4.8** developer pack installed.
3) Restore NuGet packages and build.

## Run
Set environment variables:
- `AZURE_STORAGE_CONNECTION_STRING` (optional for blob upload)
- `AZURE_SQL_CONNECTION_STRING` (optional for SQL load)

Then run:
```
Edw.Etl.exe
```

Config is in `appsettings.json`. Sample logs in `data/raw_logs/sample.jsonl`.

## Schedule
Use Windows **Task Scheduler** or run as a **WebJob** on Azure App Service (Windows).