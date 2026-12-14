# MoreMovies

MoreMovies is an ASP.NET Core MVC application for discovering films, following cinema schedules, and sharing movie activity. The application uses ASP.NET Core Identity for accounts and roles, Entity Framework Core for persistence, and SQL Server for its relational data.

## Features

- Browse and search movies by title, genre, and release year; view newest, most liked, and most discussed titles.
- Read and contribute movie ratings, likes, and comments.
- Explore news, upcoming releases, cinemas, and scheduled screenings.
- Select seats and place short-lived holds that users can confirm or release.
- Manage movie, cinema, news, and upcoming-release content with role-based access.
- Retrieve movie details through the application API.

## Technology

- .NET 10 / ASP.NET Core MVC
- ASP.NET Core Identity
- Entity Framework Core 10 and SQL Server
- xUnit test suite with in-memory and optional SQL Server integration tests

## Solution layout

| Project | Responsibility |
| --- | --- |
| `MoreMovies.Web` | MVC application, Razor pages, Identity UI, and HTTP endpoints |
| `MoreMovies.Services` | Application services and data-transfer objects |
| `MoreMovies.Data` | EF Core context and database migrations |
| `MoreMovies.Models` | Domain entities and validation rules |
| `MoreMovie.Web.Tests` | Controller, service, and integration tests |

## Prerequisites

- .NET 10 SDK
- SQL Server. LocalDB is convenient for local development on Windows; a SQL Server instance can also be used.

## Run locally

From the repository root, store the connection string in User Secrets so it is not committed to source control:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=MoreMovies;Trusted_Connection=True;TrustServerCertificate=True" --project .\MoreMovies.Web
```

Start the web application:

```powershell
dotnet run --project .\MoreMovies.Web
```

Open the local address printed by `dotnet run`. During Development, MoreMovies seeds sample accounts and content, including movies, news, upcoming titles, cinemas, screenings, and comments. The development identity flow provides a local email-confirmation link; the seeded accounts do not have a default password.

## Database and migrations

For relational databases, pending EF Core migrations run at startup when `Database:MigrateOnStartup` is enabled. This setting defaults to `true` in Development and `false` in other environments. In production, apply migrations during deployment with the command below; enable startup migration only when it is intentional for the deployment. Ensure the database connection is configured and the application identity has the required schema permissions. Lookup data such as genres, languages, and countries is ensured in every environment; demo accounts and sample content are seeded only in Development.

To apply migrations manually before starting the application, install or update the matching EF Core CLI tool and run:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.16
dotnet ef database update --project .\MoreMovies.Data --startup-project .\MoreMovies.Web
```

If `dotnet-ef` is already installed, use `dotnet tool update --global dotnet-ef --version 10.0.16` instead of the install command.

## Configuration

| Setting | Purpose |
| --- | --- |
| `ConnectionStrings:DefaultConnection` | SQL Server connection used by the application |
| `Registration:PublicOrigin` | Absolute HTTPS origin at the site root, used when generating confirmation links |
| `IEmailSender` implementation | Delivers confirmation emails outside the local Development flow |

New accounts require email confirmation. In non-Development environments, registration is available when an email sender is configured and `Registration:PublicOrigin` is set. Supply production values through the hosting platform's secret or environment-variable configuration; do not commit credentials.

## Tests

Run the test suite from the repository root:

```powershell
dotnet test .\MoreMovie.Web.Tests\MoreMovie.Web.Tests.csproj --configuration Release
```

The SQL Server seat-reservation and per-user rating integration tests run when `MOREMOVIES_SQL_TEST_CONNECTION` points to a SQL Server account that can create and drop isolated test databases. Without that variable, those SQL integration tests are skipped; the remaining tests still run.

## Continuous integration

GitHub Actions runs on pushes and pull requests. The [`.github/workflows/dotnet.yml`](.github/workflows/dotnet.yml) workflow restores the solution, builds it in Release, and runs the test project.

## Notes

- Historic movie ratings are retained as aggregate totals. Because the earlier schema did not store voter identities, those historic votes cannot be assigned to accounts or edited individually.
- Development seed data is for local evaluation only and is not created in other environments.
