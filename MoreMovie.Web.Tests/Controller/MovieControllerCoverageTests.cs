using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MoreMovie.Web.Tests.Mocks;
using MoreMovies.Data;
using MoreMovies.Services;
using MoreMovies.Services.Dto.Input;
using MoreMovies.Web.Controllers;
using MoreMovies.Web.Models;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Xunit;

namespace MoreMovie.Web.Tests.Controller;

public sealed class MovieControllerCoverageTests
{
    [Fact]
    public async Task SearchRedirectsHomeWhenQueryIsMissing()
    {
        var controller = CreateController(DatabaseMock.Instance);

        var result = Assert.IsType<RedirectToActionResult>(await controller.Search(null));

        Assert.Equal("Index", result.ActionName);
        Assert.Equal("Home", result.ControllerName);
    }

    [Fact]
    public async Task SearchReturnsMatchingMoviesInAllView()
    {
        var controller = CreateController(DatabaseMock.Instance);

        var result = Assert.IsType<ViewResult>(await controller.Search("Test movie 1"));

        Assert.Equal("All", result.ViewName);
        Assert.Contains(Assert.IsType<List<MovieViewModel>>(result.Model), movie => movie.Title == "Test movie 1");
    }

    [Fact]
    public async Task AllNewestMapsMoviesToViewModels()
    {
        var result = Assert.IsType<ViewResult>(await CreateController(DatabaseMock.Instance).AllNewest());

        Assert.Equal(10, Assert.IsType<List<MovieViewModel>>(result.Model).Count);
    }

    [Fact]
    public async Task TopMoviesActionsReturnMovieLists()
    {
        var controller = CreateController(DatabaseMock.Instance);

        Assert.Equal(5, Assert.IsType<List<MovieViewModel>>(Assert.IsType<ViewResult>(await controller.TopLiked()).Model).Count);
        Assert.Equal(5, Assert.IsType<List<MovieViewModel>>(Assert.IsType<ViewResult>(await controller.TopCommented()).Model).Count);
        Assert.Equal(10, Assert.IsType<List<MovieViewModel>>(Assert.IsType<ViewResult>(await controller.AllTopLiked()).Model).Count);
        Assert.Equal(10, Assert.IsType<List<MovieViewModel>>(Assert.IsType<ViewResult>(await controller.AllTopCommented()).Model).Count);
    }

    [Fact]
    public async Task MyLikedShowsOnlyMoviesLikedByCurrentUser()
    {
        using var db = DatabaseMock.Instance;
        var movie = db.Movies.First();
        await new MovieService(db).LikeMovie(movie.Id, "user-1");

        var result = Assert.IsType<ViewResult>(await CreateController(db, "user-1").MyLiked());

        var movies = Assert.IsType<List<MovieViewModel>>(result.Model);
        Assert.Single(movies);
        Assert.Equal(movie.Title, movies[0].Title);
    }

    [Fact]
    public async Task EditReturnsNotFoundWhenMovieDoesNotExist()
    {
        var result = await CreateController(DatabaseMock.Instance).Edit(-1);
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task EditReturnsFormForMovieOwner()
    {
        using var db = DatabaseMock.Instance;
        var movie = db.Movies.First();

        var result = Assert.IsType<ViewResult>(await CreateController(db, email: movie.Creator).Edit(movie.Id));

        var model = Assert.IsType<EditMovieInputModel>(result.Model);
        Assert.Equal(movie.Id, model.Id);
        Assert.Equal(movie.Title, model.Title);
    }

    [Fact]
    public async Task EditRedirectsWhenCurrentUserIsNotMovieOwner()
    {
        using var db = DatabaseMock.Instance;
        var movie = db.Movies.First();

        var result = Assert.IsType<RedirectToActionResult>(await CreateController(db, email: "stranger@example.test").Edit(movie.Id));

        Assert.Equal("Index", result.ActionName);
        Assert.Equal("Home", result.ControllerName);
    }

    [Fact]
    public async Task EditMovieRedirectsWhenMovieDoesNotExistOrIsNotOwned()
    {
        using var db = DatabaseMock.Instance;
        var controller = CreateController(db, email: "stranger@example.test");

        var missing = Assert.IsType<RedirectToActionResult>(await controller.EditMovie(-1, new EditMovieInputModel()));
        var foreign = Assert.IsType<RedirectToActionResult>(await controller.EditMovie(db.Movies.First().Id, new EditMovieInputModel()));

        Assert.Equal("Home", missing.ControllerName);
        Assert.Equal("Home", foreign.ControllerName);
    }

    [Fact]
    public async Task EditMovieReturnsFormWhenModelStateIsInvalid()
    {
        using var db = DatabaseMock.Instance;
        var movie = db.Movies.First();
        var controller = CreateController(db, email: movie.Creator);
        controller.ModelState.AddModelError("Title", "Required");
        var model = new EditMovieInputModel { Id = movie.Id, Title = "Updated" };

        var result = Assert.IsType<ViewResult>(await controller.EditMovie(movie.Id, model));

        Assert.Equal("Edit", result.ViewName);
        Assert.Same(model, result.Model);
        Assert.Equal("Test movie 0", movie.Title);
    }

    [Fact]
    public async Task EditMovieSavesChangesForOwner()
    {
        using var db = DatabaseMock.Instance;
        var movie = db.Movies.First();
        var controller = CreateController(db, email: movie.Creator);
        var model = new EditMovieInputModel
        {
            Id = movie.Id, Title = "Updated title", Description = "Updated description",
            HomePage = "https://example.test/new", ImageUrl = "https://example.test/new.jpg"
        };

        var result = Assert.IsType<RedirectToActionResult>(await controller.EditMovie(movie.Id, model));

        Assert.Equal("Details", result.ActionName);
        Assert.Equal("Movie", result.ControllerName);
        Assert.Equal(movie.Id, result.RouteValues["id"]);
        Assert.Equal("Updated title", movie.Title);
    }

    [Fact]
    public async Task DisLikeRemovesExistingLikeAndRedirectsToDetails()
    {
        using var db = DatabaseMock.Instance;
        var movie = db.Movies.First();
        var service = new MovieService(db);
        await service.LikeMovie(movie.Id, "user-1");

        var result = Assert.IsType<RedirectToActionResult>(await CreateController(db, "user-1").DisLike(movie.Id));

        Assert.Equal("Details", result.ActionName);
        Assert.Equal("Movie", result.ControllerName);
        Assert.Equal(0, movie.Likes);
        Assert.False(service.IsUserLiked(movie.Id, "user-1"));
    }

    private static MovieController CreateController(ApplicationDbContext db, string userId = "user-1", string email = "owner@example.test")
    {
        var controller = new MovieController(new MovieService(db), new CommentService(db), new ActorService(db),
            new LanguageService(db), new GenreService(db), new CountryService(db), null)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                    {
                        new Claim(ClaimTypes.NameIdentifier, userId),
                        new Claim(ClaimTypes.Email, email)
                    }, "test"))
                }
            }
        };
        return controller;
    }
}






