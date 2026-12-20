# SAEI | سعي

ASP.NET Core MVC and EF Core platform for jobs, internships, freelance projects, courses and events.

## Local setup

Install .NET 10 SDK and SQL Server Express LocalDB on Windows. Open Masterpice.slnx in Visual Studio or run these commands from the repository root in PowerShell.

```powershell
cd Masterpice
dotnet restore
dotnet tool install --global dotnet-ef --version "10.*"
dotnet ef database update
dotnet dev-certs https --trust
dotnet run --launch-profile https
```

Skip tool installation if EF tools 10 are installed. For another SQL Server instance set ConnectionStrings:DefaultConnection with dotnet user-secrets before running migrations. A fresh database does not transfer existing accounts, enrolments or projects. Restore an authorized database backup privately for existing data and apply pending migrations.

## Optional integrations

Use Development user secrets from the project folder. Replace placeholders with sandbox application credentials. Do not commit keys or database backups.

```powershell
dotnet user-secrets set "PayPal:ClientId" "<sandbox client ID>"
dotnet user-secrets set "PayPal:ClientSecret" "<sandbox client secret>"
dotnet user-secrets set "PayPal:SiteUrl" "https://localhost:7217"
```

For webhook delivery configure a public HTTPS endpoint and PayPal:WebhookId. Keep the application running for background payment checks. For local AI install Ollama, run `ollama pull qwen3:4b` and start the local Ollama service.

## Media

Keep private uploads outside wwwroot. Copy App_Data securely alongside the corresponding database when moving installations. To use a different private storage directory set Saei:MediaRoot and preserve the subdirectory layout. Uploaded videos, documents and test fixtures are excluded from Git.

