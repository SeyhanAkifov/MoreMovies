using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MoreMovies.Data;
using MoreMovies.Models;
using MoreMovies.Services;
using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace MoreMovie.Web.Tests.Integration;

public sealed class MovieRatingSqlTests
{
    private const string ConnectionVariable = "MOREMOVIES_SQL_TEST_CONNECTION";

    [SqlMovieRatingTest]
    public async Task RelationalRatingsCanBeReplacedWithoutAddingVotes()
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable(ConnectionVariable))
        {
            InitialCatalog = $"MoreMoviesRatingTest_{Guid.NewGuid():N}"
        };
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connection.ConnectionString).Options;
        await using var db = new ApplicationDbContext(options);
        try
        {
            await db.Database.MigrateAsync();
            db.Users.AddRange(
                new IdentityUser { Id = "rating-user-1", UserName = "rating-user-1" },
                new IdentityUser { Id = "rating-user-2", UserName = "rating-user-2" });
            var movie = new Movie
            {
                Creator = "owner", Title = "Relational ratings", Description = "Rating integration test",
                HomePage = "https://example.test/movie", ImageUrl = "https://example.test/poster.jpg",
                ReleaseDate = new DateTime(2026, 1, 1), Budget = 100
            };
            db.Movies.Add(movie);
            await db.SaveChangesAsync();
            var service = new MovieService(db);

            Assert.True(await service.RateMovie(1, movie.Id, "rating-user-1"));
            Assert.True(await service.RateMovie(3, movie.Id, "rating-user-1"));
            Assert.True(await service.RateMovie(1, movie.Id, "rating-user-2"));
            Assert.True(await service.RateMovie(2, movie.Id, "rating-user-1"));

            var savedMovie = await db.Movies.AsNoTracking().SingleAsync(x => x.Id == movie.Id);
            Assert.Equal(3, savedMovie.Rating);
            Assert.Equal(2, savedMovie.RatingCount);
            Assert.Equal(2, await db.MovieRatings.CountAsync(x => x.MovieId == movie.Id));
            Assert.Equal(2, await db.MovieRatings.Where(x => x.MovieId == movie.Id && x.UserId == "rating-user-1")
                .Select(x => x.Value).SingleAsync());
            Assert.False(await service.RateMovie(5, -1, "rating-user-1"));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private sealed class SqlMovieRatingTestAttribute : FactAttribute
    {
        public SqlMovieRatingTestAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionVariable)))
            {
                Skip = $"Set {ConnectionVariable} to a SQL Server with database creation access.";
            }
        }
    }
}





