# MoreMovies

MoreMovies is an ASP.NET Core MVC application for browsing films, news and cinema showtimes. It targets .NET 10 and uses SQL Server with Entity Framework Core and ASP.NET Core Identity.

## Requirements

- .NET 10 SDK
- SQL Server (LocalDB, Developer Edition or another SQL Server instance)

## Run locally

Set a local connection string with User Secrets so credentials stay out of the repository:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=MoreMovies;Trusted_Connection=True;TrustServerCertificate=True" --project MoreMovies.Web
dotnet run --project MoreMovies.Web
```

Development startup applies pending migrations and adds sample content. Demo accounts have no default password; register a local account and use the development confirmation link.

## Tests

```powershell
dotnet test MoreMovie.Web.Tests
```

The SQL Server concurrency tests run when `MOREMOVIES_SQL_TEST_CONNECTION` points to a SQL Server account allowed to create and drop test databases. Without it, those tests are skipped; the remaining unit and application tests still run.

## Production setup

Provide `ConnectionStrings:DefaultConnection`, an email sender, and `Registration:PublicOrigin` (the public HTTPS origin). Registration remains unavailable until email confirmation can be delivered.

Install the EF Core CLI once if it is not already available:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.15
```

Production does not apply schema changes on startup by default. Apply migrations as part of deployment, then start the application:

```powershell
dotnet ef database update --project MoreMovies.Data --startup-project MoreMovies.Web
```

For a single-instance deployment that intentionally applies migrations at startup, set `Database:MigrateOnStartup` to `true`. In Development it defaults to `true`; outside Development it defaults to `false`.

Demo users, films, news, comments and sample screenings are seeded only in Development. Production startup still ensures the lookup data (genres, languages and countries) exists.

Ratings recorded before the per-account rating feature are retained as anonymous aggregate votes. Since the old schema did not store voter identities, those historic votes cannot be linked to accounts or edited.
