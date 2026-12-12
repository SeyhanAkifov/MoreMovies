using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Language.Flow;
using MoreMovies.Models;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Xunit;

namespace MoreMovie.Web.Tests.Models;

public sealed class ModelBehaviorTests
{
    [Fact]
    public void IdentityNameExtensionsReadClaimsAndReturnEmptyWhenMissing()
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.GivenName, "Ada"),
            new Claim(ClaimTypes.Surname, "Lovelace")
        });

        Assert.Equal("Ada", identity.FirstName());
        Assert.Equal("Lovelace", identity.LastName());
        Assert.Equal(string.Empty, new ClaimsIdentity().FirstName());
        Assert.Equal(string.Empty, new ClaimsIdentity().LastName());
    }

    [Theory]
    [InlineData("Admin", true)]
    [InlineData("User", true)]
    [InlineData("Manager", true)]
    [InlineData("Guest", false)]
    [InlineData(null, false)]
    public void BuiltInRoleRecognitionMatchesSupportedRoles(string role, bool expected)
    {
        Assert.Equal(expected, RoleNames.IsBuiltIn(role));
    }

    [Fact]
    public async Task ClaimsPrincipalFactoryAddsNamesWhenPresent()
    {
        var user = new ApplicationUser { Id = "user-1", UserName = "ada", FirstName = "Ada", LastName = "Lovelace" };
        var factory = CreateClaimsFactory(user);

        var principal = await factory.CreateAsync(user);

        Assert.Equal("Ada", principal.FindFirstValue(ClaimTypes.GivenName));
        Assert.Equal("Lovelace", principal.FindFirstValue(ClaimTypes.Surname));
        Assert.Equal("user-1", principal.FindFirstValue(ClaimTypes.NameIdentifier));
    }

    [Theory]
    [InlineData("", "", false, false)]
    [InlineData(" ", "Lovelace", false, true)]
    [InlineData("Ada", "\t", true, false)]
    public async Task ClaimsPrincipalFactoryOmitsBlankNameClaims(string firstName, string lastName, bool expectsFirstName, bool expectsLastName)
    {
        var user = new ApplicationUser { Id = "user-2", UserName = "ada", FirstName = firstName, LastName = lastName };
        var principal = await CreateClaimsFactory(user).CreateAsync(user);

        Assert.Equal(expectsFirstName ? firstName : null, principal.FindFirst(ClaimTypes.GivenName)?.Value);
        Assert.Equal(expectsLastName ? lastName : null, principal.FindFirst(ClaimTypes.Surname)?.Value);
    }

    [Fact]
    public void ApplicationUserStoresPersonalNamesAndMovieCollection()
    {
        var likedMovie = new UserMovie { MovieId = 7, UserId = "user-1" };
        var user = new ApplicationUser { FirstName = "Ada", LastName = "Lovelace", Movies = new List<UserMovie> { likedMovie } };

        Assert.Equal("Ada", user.FirstName);
        Assert.Equal("Lovelace", user.LastName);
        Assert.Same(likedMovie, Assert.Single(user.Movies));
    }

    [Fact]
    public void EntityValidationEnforcesActorCountryAndGenreLengths()
    {
        Assert.False(IsValid(new Actor { Name = null }));
        Assert.False(IsValid(new Actor { Name = new string('A', DataConstants.ActorMaxNameLength + 1) }));
        Assert.True(IsValid(new Actor { Name = "Actor" }));

        Assert.False(IsValid(new Country { Name = null }));
        Assert.False(IsValid(new Country { Name = new string('C', DataConstants.CountryMaxNameLength + 1) }));
        Assert.False(IsValid(new Country { Name = "Canada", CountryCode = "TOOLONG" }));
        Assert.True(IsValid(new Country { Name = "Canada", CountryCode = "CA" }));

        Assert.False(IsValid(new Genre { Name = null }));
        Assert.False(IsValid(new Genre { Name = new string('G', DataConstants.GenreMaxNameLength + 1) }));
        Assert.True(IsValid(new Genre { Name = "Drama" }));
    }

    [Fact]
    public void AssociationModelsKeepAssignedKeysAndReferences()
    {
        var movie = new Movie { Id = 13, Title = "Test" };
        var actor = new Actor { Id = 3, Name = "Actor" };
        var comment = new Comment { Id = 9, Description = "Comment" };
        var language = new Language { Id = 2, Name = "English" };
        var country = new Country { Id = 4, Name = "Canada" };
        var genre = new Genre { Id = 5, Name = "Drama" };

        var movieActor = new MovieActor { MovieId = movie.Id, Movie = movie, ActorId = actor.Id, Actor = actor };
        var movieComment = new MovieComment { MovieId = movie.Id, Movie = movie, CommentId = comment.Id, Comment = comment };
        var movieLanguage = new MovieLanguage { MovieId = movie.Id, Movie = movie, LanguageId = language.Id, Language = language };
        var movieCountry = new MovieCountry { MovieId = movie.Id, Movie = movie, CountryId = country.Id, Country = country };
        var movieGenre = new MovieGenre { MovieId = movie.Id, Movie = movie, GenreId = genre.Id, Genre = genre };
        var userMovie = new UserMovie { MovieId = movie.Id, Movies = movie, UserId = "user-1", User = new IdentityUser { Id = "user-1" } };

        Assert.Same(movie, movieActor.Movie);
        Assert.Same(actor, movieActor.Actor);
        Assert.Equal((13, 3), (movieActor.MovieId, movieActor.ActorId));
        Assert.Same(movie, movieComment.Movie);
        Assert.Same(comment, movieComment.Comment);
        Assert.Equal((13, 9), (movieComment.MovieId, movieComment.CommentId));
        Assert.Same(movie, movieLanguage.Movie);
        Assert.Same(language, movieLanguage.Language);
        Assert.Equal((13, 2), (movieLanguage.MovieId, movieLanguage.LanguageId));
        Assert.Same(movie, movieCountry.Movie);
        Assert.Same(country, movieCountry.Country);
        Assert.Equal((13, 4), (movieCountry.MovieId, movieCountry.CountryId));
        Assert.Same(movie, movieGenre.Movie);
        Assert.Same(genre, movieGenre.Genre);
        Assert.Equal((13, 5), (movieGenre.MovieId, movieGenre.GenreId));
        Assert.Same(movie, userMovie.Movies);
        Assert.Equal("user-1", userMovie.User.Id);
        Assert.Equal(13, userMovie.MovieId);
    }

    private static AppClaimsPrincipalFactory CreateClaimsFactory(ApplicationUser user)
    {
        var userStore = new Mock<IUserStore<ApplicationUser>>();
        var userManager = new Mock<UserManager<ApplicationUser>>(
            userStore.Object,
            Options.Create(new IdentityOptions()),
            new PasswordHasher<ApplicationUser>(),
            new IUserValidator<ApplicationUser>[0],
            new IPasswordValidator<ApplicationUser>[0],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            new ServiceCollection().BuildServiceProvider(),
            NullLogger<UserManager<ApplicationUser>>.Instance);
        userManager.Setup(manager => manager.GetUserIdAsync(user)).ReturnsAsync(user.Id);
        userManager.Setup(manager => manager.GetUserNameAsync(user)).ReturnsAsync(user.UserName);
        userManager.Setup(manager => manager.GetClaimsAsync(user)).ReturnsAsync(new List<Claim>());
        userManager.Setup(manager => manager.GetRolesAsync(user)).ReturnsAsync(new List<string>());

        var roleStore = new Mock<IRoleStore<IdentityRole>>();
        var roleManager = new Mock<RoleManager<IdentityRole>>(
            roleStore.Object,
            new IRoleValidator<IdentityRole>[0],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            NullLogger<RoleManager<IdentityRole>>.Instance);

        return new AppClaimsPrincipalFactory(userManager.Object, roleManager.Object, Options.Create(new IdentityOptions()));
    }

    private static bool IsValid(object model) => Validator.TryValidateObject(
        model, new ValidationContext(model), new List<ValidationResult>(), validateAllProperties: true);
}






