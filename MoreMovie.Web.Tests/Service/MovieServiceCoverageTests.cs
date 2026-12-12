using Microsoft.EntityFrameworkCore;
using MoreMovies.Data;
using MoreMovies.Models;
using MoreMovies.Services;
using MoreMovies.Services.Dto.Input;
using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace MoreMovie.Web.Tests.Service;

public sealed class MovieServiceCoverageTests
{
    [Fact]
    public async Task AddMovieMapsFieldsAndReusesOrCreatesActors()
    {
        await using var db = CreateContext();
        var language = new Language { Name = "English" };
        var genre = new Genre { Name = "Drama" };
        var country = new Country { Name = "USA" };
        var existingActor = new Actor { Name = "Known Actor" };
        db.AddRange(language, genre, country, existingActor);
        await db.SaveChangesAsync();

        await new MovieService(db).AddMovie(new AddMovieInputModel
        {
            Creator = "owner@example.test", Title = "New Film", Description = "A description",
            ReleaseDate = "12/05/2024", Budget = 123.45m, HomePage = "https://video.example/watch?v=abc",
            Image = "https://image.example/poster.jpg", Language = "English", Genre = "Drama", Country = "USA",
            Actors = "Known Actor, New Actor"
        });

        var movie = await db.Movies.Include(x => x.Language).ThenInclude(x => x.Language)
            .Include(x => x.Genre).ThenInclude(x => x.Genre)
            .Include(x => x.Country).ThenInclude(x => x.Country)
            .Include(x => x.Actors).ThenInclude(x => x.Actor).SingleAsync();
        Assert.Equal("New Film", movie.Title);
        Assert.Equal("owner@example.test", movie.Creator);
        Assert.Equal(new DateTime(2024, 5, 12), movie.ReleaseDate);
        Assert.Equal(123.45m, movie.Budget);
        Assert.Equal("https://video.example/embed/abc", movie.HomePage);
        Assert.Equal("English", movie.Language.Language.Name);
        Assert.Equal("Drama", movie.Genre.Genre.Name);
        Assert.Equal("USA", movie.Country.Country.Name);
        Assert.Equal(new[] { "Known Actor", "New Actor" }, movie.Actors.Select(x => x.Actor.Name).OrderBy(x => x));
        Assert.Equal(2, await db.Actors.CountAsync());
    }

    [Fact]
    public async Task SearchMovieMatchesPartialTitleWithoutCaseSensitivity()
    {
        await using var db = CreateContext();
        db.Movies.AddRange(Movie("The Quiet Sea"), Movie("A QUIET NIGHT"), Movie("Loud City"));
        await db.SaveChangesAsync();

        var result = await new MovieService(db).SearchMovie("quiet");

        Assert.Equal(new[] { "A QUIET NIGHT", "The Quiet Sea" }, result.Select(x => x.Title).OrderBy(x => x));
    }

    [Fact]
    public async Task GetAllMyMovieFiltersByCreatorAndProjectsMovieFields()
    {
        await using var db = CreateContext();
        db.Movies.AddRange(
            Movie("Mine", "owner", likes: 3, rating: 4, ratingCount: 1),
            Movie("Theirs", "another-owner"));
        await db.SaveChangesAsync();

        var result = await new MovieService(db).GetAllMyMovie("owner");

        var movie = Assert.Single(result);
        Assert.Equal("Mine", movie.Title);
        Assert.Equal(3, movie.Likes);
        Assert.Equal(4, movie.Rating);
        Assert.Equal(1, movie.RatingCount);
    }

    [Fact]
    public async Task GetMovieWithIdReturnsDetailsOrNullWhenMissing()
    {
        await using var db = CreateContext();
        var movie = Movie("Selected", "owner", likes: 2, rating: 4, ratingCount: 1);
        movie.IsUserLiked = true;
        db.Movies.Add(movie);
        await db.SaveChangesAsync();

        var service = new MovieService(db);
        var result = await service.GetMovieWithId(movie.Id);

        Assert.NotNull(result);
        Assert.Equal("Selected", result.Title);
        Assert.Equal(2, result.Likes);
        Assert.Equal(4, result.Rating);
        Assert.True(result.IsUserLiked);
        Assert.Null(await service.GetMovieWithId(-1));
    }

    [Fact]
    public async Task GetDetailsProjectsRelatedMetadataAndReturnsNullForMissingMovie()
    {
        await using var db = CreateContext();
        var movie = Movie("Metadata", "owner");
        movie.Language = new MovieLanguage { Language = new Language { Name = "English" } };
        movie.Genre = new MovieGenre { Genre = new Genre { Name = "Drama" } };
        movie.Country = new MovieCountry { Country = new Country { Name = "USA" } };
        db.Movies.Add(movie);
        await db.SaveChangesAsync();

        var service = new MovieService(db);
        var result = await service.GetDetails(movie.Id);

        Assert.NotNull(result);
        Assert.Equal(movie.Id, result.Id);
        Assert.Equal("A description", result.Description);
        Assert.Equal("English", result.Language);
        Assert.Equal("Drama", result.Genre);
        Assert.Equal("USA", result.Country);
        Assert.Equal(movie.HomePage, result.HomePage);
        Assert.Null(await service.GetDetails(-1));
    }

    [Fact]
    public async Task TopLikedMoviesAreOrderedAndLimitedToFive()
    {
        await using var db = CreateContext();
        db.Movies.AddRange(Enumerable.Range(0, 7).Select(i => Movie($"Film {i}", likes: i)));
        await db.SaveChangesAsync();

        var service = new MovieService(db);
        var topFive = await service.GetTopLikedMovie();
        var all = await service.GetTopLikedAllMovie();

        Assert.Equal(5, topFive.Count);
        Assert.Equal(new[] { 6, 5, 4, 3, 2 }, topFive.Select(x => x.Likes));
        Assert.Equal(7, all.Count);
        Assert.Equal(Enumerable.Range(0, 7).Reverse(), all.Select(x => x.Likes));
    }

    [Fact]
    public async Task UserLikedMoviesAreScopedToUser()
    {
        await using var db = CreateContext();
        var liked = Movie("Liked");
        var other = Movie("Not liked");
        db.Movies.AddRange(liked, other);
        await db.SaveChangesAsync();
        db.UserMovies.AddRange(
            new UserMovie { MovieId = liked.Id, UserId = "user-1", Movies = liked },
            new UserMovie { MovieId = other.Id, UserId = "user-2", Movies = other });
        await db.SaveChangesAsync();

        var service = new MovieService(db);
        Assert.True(service.IsUserLiked(liked.Id, "user-1"));
        Assert.False(service.IsUserLiked(liked.Id, "user-2"));
        Assert.Equal("Liked", Assert.Single(await service.GetAllMyLiked("user-1")).Title);
        Assert.Empty(await service.GetAllMyLiked("unknown-user"));
    }

    [Fact]
    public async Task LikeAndDislikeUpdateCountAndUserRelationship()
    {
        await using var db = CreateContext();
        var movie = Movie("Likeable", likes: 0);
        db.Movies.Add(movie);
        await db.SaveChangesAsync();
        var service = new MovieService(db);

        await service.LikeMovie(movie.Id, "user-1");
        Assert.Equal(1, movie.Likes);
        Assert.True(service.IsUserLiked(movie.Id, "user-1"));
        await service.DisLikeMovie(movie.Id, "user-1");

        Assert.Equal(0, movie.Likes);
        Assert.False(service.IsUserLiked(movie.Id, "user-1"));
    }

    [Fact]
    public async Task EditMovieUpdatesEditableFields()
    {
        await using var db = CreateContext();
        var movie = Movie("Before");
        db.Movies.Add(movie);
        await db.SaveChangesAsync();

        await new MovieService(db).EditMovieWithId(movie.Id, new EditMovieInputModel
        {
            Title = "After", Description = "Updated", HomePage = "https://example.test/new",
            ImageUrl = "https://example.test/new.jpg"
        });

        Assert.Equal("After", movie.Title);
        Assert.Equal("Updated", movie.Description);
        Assert.Equal("https://example.test/new", movie.HomePage);
        Assert.Equal("https://example.test/new.jpg", movie.ImageUrl);
    }

    [Fact]
    public async Task DeleteMovieRemovesMovie()
    {
        await using var db = CreateContext();
        var movie = Movie("To delete");
        db.Movies.Add(movie);
        await db.SaveChangesAsync();

        await new MovieService(db).DeleteMovie(movie.Id);

        Assert.Empty(await db.Movies.ToListAsync());
    }

    [Fact]
    public async Task RateMovieReturnsFalseWhenMovieDoesNotExist()
    {
        await using var db = CreateContext();

        Assert.False(await new MovieService(db).RateMovie(3, -1, "user-1"));
    }

    [Theory]
    [InlineData(0, "user-1")]
    [InlineData(6, "user-1")]
    [InlineData(3, "")]
    [InlineData(3, " ")]
    public async Task RateMovieRejectsInvalidRatingOrUser(int rating, string userId)
    {
        await using var db = CreateContext();

        await Assert.ThrowsAnyAsync<ArgumentException>(() => new MovieService(db).RateMovie(rating, 1, userId));
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static Movie Movie(string title, string creator = "owner", int likes = 0, int rating = 0, int ratingCount = 0) => new()
    {
        Creator = creator,
        Title = title,
        Description = "A description",
        HomePage = "https://example.test/watch",
        ImageUrl = "https://example.test/poster.jpg",
        ReleaseDate = new DateTime(2024, 1, 1),
        Likes = likes,
        Rating = rating,
        RatingCount = ratingCount
    };
}
