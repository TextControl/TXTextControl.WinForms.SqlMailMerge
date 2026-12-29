# SQL Mail Merge in WinForms

Select an invoice in the native TX sidebar. In Invoices, choose Preview selected invoice or Generate all DOCX + PDF. The File menu opens a separate template editor, imports/saves templates and chooses an output folder. The default SQLite database is seeded idempotently; invoice item counts are 2, 3 and 4. Alpine Retail has subtotal $775.00, tax $147.25 and total $922.25.

## Requirements

- Windows x64 and .NET 10 SDK (developed with SDK 10.0.303).
- TX Text Control .NET for Windows Forms SDK **34.0.5** from the official Text Control NuGet feed. Native runtime assembly: **34.0.1900.500**.
- An installed, valid development/trial license. The SDK and proprietary runtime are restored separately and are not distributed in this repository.
- Professional or Enterprise-capable licensing for the demonstrated editor features; the integration checks used Enterprise.

## Restore and run

Configure the official Text Control source and its authentication using your existing Visual Studio/NuGet setup. The included NuGet.Config contains only the non-secret source address and package mapping. Do not put credentials in the repository.

```powershell
dotnet restore
dotnet build -c Release --no-restore
dotnet run -c Release --no-build
```

The application uses a standard STA entry point. All sample documents and business records are fictional and original. Assets are copied relative to AppContext.BaseDirectory; no development-machine paths are required. Runtime output goes to LocalApplicationData/TextControlSamples unless a workflow offers a different destination.

## Workflow check

```powershell
dotnet run -c Release -- --self-test
```

Run this on an interactive Windows desktop with the licensed runtime. The check drives the actual form and native document engine on the UI STA, writes output documents, and records PASS or an exception in test-result.txt in the sample output folder. It exits with code 0 on success. A successful build alone is not a workflow check.

## Source layout

- Program.cs: STA startup and repeatable workflow check.
- SampleForm.cs: scenario UI and document actions.
- Common/EditorWindow.cs: native TX ribbon, application menu, sidebars and file dialogs.
- Common/DocumentFactory.cs: original DOCX source creation using standard Open XML parts.
- Assets/: editable source documents.
- SampleOutput/: example output from the actual TX engine.

## Boundaries

The interactive application and database tests use SQLite. SQL Server integration uses the same typed model through ReadSqlServer(connectionString); supply the connection from your application configuration and use sqlserver-schema.sql. The SQL Server adapter is compiled but was not run against a live SQL Server in these checks. All SQL filters are parameterized. Business tax policy and authorization belong to the integrating application.

Documentation: https://docs.textcontrol.com/tx-text-control-dotnet-winforms/
