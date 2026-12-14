using Microsoft.EntityFrameworkCore;
using MoreMovies.Data;
using MoreMovies.Models;
using MoreMovies.Services;
using MoreMovies.Services.Dto.Input;
using System;
using System.Threading.Tasks;
using Xunit;

namespace MoreMovie.Web.Tests.Service;

public sealed class MissingEntityBehaviorTests
{
    [Fact]
    public async Task MissingNewsLookupReturnsNullAndDeleteIsSafe()
    {
        await using var db = CreateContext();
        var service = new NewsService(db);

        Assert.Null(await service.GetNewsWithId(99));
        await service.Delete(99);

        Assert.Empty(await db.News.ToListAsync());
    }

    [Fact]
    public async Task MissingComingSoonLookupReturnsNullAndDeleteIsSafe()
    {
        await using var db = CreateContext();
        var service = new ComingSoonService(db);

        Assert.Null(await service.GetWithId(99));
        await service.Delete(99);

        Assert.Empty(await db.ComingSoons.ToListAsync());
    }

    [Fact]
    public async Task MissingMovieEditDeleteLikeAndDislikeAreSafe()
    {
        await using var db = CreateContext();
        var service = new MovieService(db);
        var edit = new EditMovieInputModel
        {
            Title = "Updated", Description = "Updated description",
            HomePage = "https://example.test/updated", ImageUrl = "https://example.test/updated.jpg"
        };

        await service.EditMovieWithId(99, edit);
        await service.DeleteMovie(99);
        await service.LikeMovie(99, "user-1");
        await service.DisLikeMovie(99, "user-1");

        Assert.Empty(await db.Movies.ToListAsync());
        Assert.Empty(await db.UserMovies.ToListAsync());
    }

    [Fact]
    public async Task DislikeWithoutExistingUserLikeDoesNotChangeMovieCount()
    {
        await using var db = CreateContext();
        var movie = new Movie
        {
            Creator = "owner", Title = "Liked", Description = "Test movie",
            HomePage = "https://example.test/movie", ImageUrl = "https://example.test/poster.jpg",
            ReleaseDate = new DateTime(2026, 1, 1), Likes = 2
        };
        db.Movies.Add(movie);
        await db.SaveChangesAsync();

        await new MovieService(db).DisLikeMovie(movie.Id, "user-without-like");

        Assert.Equal(2, movie.Likes);
        Assert.Empty(await db.UserMovies.ToListAsync());
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }
}
