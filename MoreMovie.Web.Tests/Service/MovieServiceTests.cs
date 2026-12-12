using MoreMovie.Web.Tests.Mocks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MoreMovies.Data;
using MoreMovies.Models;
using MoreMovies.Services;
using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace MoreMovie.Web.Tests.Service
{
    public class MovieServiceTests
    {
        [Fact]
        public async Task AllNewestAddedShouldReturnCorrectOrderedList()
        {
            var data = DatabaseMock.Instance;
            var commentService = new CommentService(data);
            var languageService = new LanguageService(data);
            var countryService = new CountryService(data);
            var genreService = new GenreService(data);
            var newsService = new NewsService(data);
            var actorService = new ActorService(data);
            var movieService = new MovieService(data);

            //Act
            var newstMovies = await movieService.GetNewestAddedAllMovie();
            var allMovies = data.Movies.OrderByDescending(x => x.ReleaseDate);

            var newestFirst = newstMovies.First();
            var allFirst = allMovies.First();

            //Assert
            Assert.Equal(newstMovies.Count, allMovies.Count());
            Assert.Equal(newestFirst.Id, allFirst.Id);
        }

        [Fact]
        public async Task NewestAddedShouldReturnCorrectOrderedList()
        {
            var data = DatabaseMock.Instance;
            var commentService = new CommentService(data);
            var languageService = new LanguageService(data);
            var countryService = new CountryService(data);
            var genreService = new GenreService(data);
            var newsService = new NewsService(data);
            var actorService = new ActorService(data);
            var movieService = new MovieService(data);

            //Act
            var newstMovies = await movieService.GetNewestAddedMovie();
            var expectedCount = 5;

            //Assert
            Assert.Equal(expectedCount, newstMovies.Count);

        }

        [Fact]
        public async Task AllTopCommentedShouldReturnCorrectOrderedList()
        {
            var data = DatabaseMock.Instance;
            var commentService = new CommentService(data);
            var languageService = new LanguageService(data);
            var countryService = new CountryService(data);
            var genreService = new GenreService(data);
            var newsService = new NewsService(data);
            var actorService = new ActorService(data);
            var movieService = new MovieService(data);

            //Act
            var topCommentedMovies = await movieService.GetTopCommentedAllMovie();
            var allMovies = data.Movies.OrderByDescending(x => x.Comments.Count);

            var newestFirst = topCommentedMovies.First();
            var allFirst = allMovies.First();

            //Assert
            Assert.Equal(topCommentedMovies.Count, allMovies.Count());
            Assert.Equal(newestFirst.Id, allFirst.Id);
        }

        [Fact]
        public async Task TopCommentedShouldReturnCorrectOrderedList()
        {
            var data = DatabaseMock.Instance;
            var commentService = new CommentService(data);
            var languageService = new LanguageService(data);
            var countryService = new CountryService(data);
            var genreService = new GenreService(data);
            var newsService = new NewsService(data);
            var actorService = new ActorService(data);
            var movieService = new MovieService(data);

            //Act
            var topCommentedMovies = await movieService.GetTopCommentedMovie();

            var expectedCount = 5;
            //Assert
            Assert.Equal(expectedCount, topCommentedMovies.Count);

        }

        [Fact]
        public async Task AllTopLikedShouldReturnCorrectOrderedList()
        {
            var data = DatabaseMock.Instance;
            var commentService = new CommentService(data);
            var languageService = new LanguageService(data);
            var countryService = new CountryService(data);
            var genreService = new GenreService(data);
            var newsService = new NewsService(data);
            var actorService = new ActorService(data);
            var movieService = new MovieService(data);

            //Act
            var topCommentedMovies = await movieService.GetTopLikedAllMovie();
            var allMovies = data.Movies.OrderByDescending(x => x.Likes);

            var newestFirst = topCommentedMovies.First();
            var allFirst = allMovies.First();

            //Assert
            Assert.Equal(topCommentedMovies.Count, allMovies.Count());
            Assert.Equal(newestFirst.Id, allFirst.Id);
        }

        [Fact]
        public async Task TopLikedShouldReturnCorrectOrderedList()
        {
            var data = DatabaseMock.Instance;
            var commentService = new CommentService(data);
            var languageService = new LanguageService(data);
            var countryService = new CountryService(data);
            var genreService = new GenreService(data);
            var newsService = new NewsService(data);
            var actorService = new ActorService(data);
            var movieService = new MovieService(data);

            //Act
            var topCommentedMovies = await movieService.GetTopLikedMovie();

            var expectedCount = 5;
            //Assert
            Assert.Equal(expectedCount, topCommentedMovies.Count);

        }

        [Fact]
        public async Task SearchByGenreShouldReturnCorrectCount()
        {
            var data = DatabaseMock.Instance;
            var commentService = new CommentService(data);
            var languageService = new LanguageService(data);
            var countryService = new CountryService(data);
            var genreService = new GenreService(data);
            var newsService = new NewsService(data);
            var actorService = new ActorService(data);
            var movieService = new MovieService(data);

            data.Movies.Add(new Movie
            {
                Creator = "Admin1@abv.bg",
                Title = "Search test movie",
                Description = "Test movie description",
                HomePage = "http://test.com",
                ImageUrl = "http://test.com/image.jpg",
                Genre = new MovieGenre { Genre = new Genre { Name = "Action" } }
            });

            data.SaveChanges();
            //Act
            var result = await movieService.SearchMovieByGenre("Action");

            //Assert
            Assert.Equal(1, result.Count);

        }

        [Fact]
        public async Task SearchByYearShouldReturnCorrectCount()
        {
            var data = DatabaseMock.Instance;
            var commentService = new CommentService(data);
            var languageService = new LanguageService(data);
            var countryService = new CountryService(data);
            var genreService = new GenreService(data);
            var newsService = new NewsService(data);
            var actorService = new ActorService(data);
            var movieService = new MovieService(data);

            data.Movies.Add(new Movie
            {
                Creator = "Admin1@abv.bg",
                Title = "Search test movie",
                Description = "Test movie description",
                HomePage = "http://test.com",
                ImageUrl = "http://test.com/image.jpg",
                ReleaseDate = DateTime.ParseExact("01/01/1983", "dd/MM/yyyy", CultureInfo.InvariantCulture),
            });

            data.SaveChanges();
            //Act
            var result = await movieService.SearchMovieByYear(1983);

            //Assert
            Assert.Equal(1, result.Count);


        }
        [Fact]
        public async Task RatingCanBeChangedWithoutCountingAnotherVote()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            await using var data = new ApplicationDbContext(options);
            data.Users.AddRange(
                new IdentityUser { Id = "user-1", UserName = "user-1" },
                new IdentityUser { Id = "user-2", UserName = "user-2" });
            var movie = new Movie
            {
                Creator = "owner",
                Title = "Rating test",
                Description = "Rating test movie",
                HomePage = "https://example.invalid",
                ImageUrl = "https://example.invalid/poster.jpg",
                ReleaseDate = new DateTime(2026, 1, 1)
            };
            data.Movies.Add(movie);
            await data.SaveChangesAsync();

            var service = new MovieService(data);
            Assert.True(await service.RateMovie(5, movie.Id, "user-1"));
            Assert.True(await service.RateMovie(2, movie.Id, "user-1"));
            Assert.True(await service.RateMovie(4, movie.Id, "user-2"));

            Assert.Equal(6, movie.Rating);
            Assert.Equal(2, movie.RatingCount);
            Assert.Equal(2, await data.MovieRatings.CountAsync());
        }
    }
}
