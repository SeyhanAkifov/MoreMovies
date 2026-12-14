using MoreMovies.Web.MappingConfiguration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using MoreMovies.Services.Dto.Input;
using MoreMovies.Services.Dto.Output;
using MoreMovies.Services.Interfaces;
using MoreMovies.Web.Hubs;
using MoreMovies.Web.Models;
using MoreMovies.Web.Models.Movie;
using System.Collections.Generic;
using System;
using System.Linq;
using System.Globalization;
using System.Security.Claims;
using System.Threading.Tasks;

namespace MoreMovies.Web.Controllers
{
    public class MovieController : Controller
    {
        private readonly IMovieService movieService;
        private readonly ICommentService commentService;
        private readonly IActorService actorService;
        private readonly ILanguageService languageService;
        private readonly IGenreService genreService;
        private readonly ICountryService countryService;
        private readonly IHubContext<MovieHub> movieHub;


        public MovieController(
            IMovieService movieService,
            ICommentService commentService,
            IActorService actorService,
            ILanguageService languageService,
            IGenreService genreService,
            ICountryService countryService,
            IHubContext<MovieHub> movieHub)
        {
            this.movieService = movieService;
            this.commentService = commentService;
            this.actorService = actorService;
            this.languageService = languageService;
            this.genreService = genreService;
            this.countryService = countryService;
            this.movieHub = movieHub;
        }

        [Authorize]
        [HttpGet]
        public IActionResult InCinema()
        {
            return this.View();
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (id != 0)
            {
                var movie = await movieService.GetMovieWithId(id);
                if (movie is null)
                {
                    return NotFound();
                }

                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                movie.IsUserLiked = movieService.IsUserLiked(id, userId);

                var result = movie.ToViewModel();

                result.Comments = this.commentService.GetMovieComments(result.Id);

                result.Actors = this.actorService.GetMovieActors(result.Id);

                return View(result);
            }
            else
            {
                return this.View(null);
            }
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> RateMovie(int rating, int movieId)
        {
            if (!ModelState.IsValid || rating is < 1 or > 5)
            {
                return BadRequest("Choose a rating from 1 to 5 stars.");
            }

            if (!await movieService.RateMovie(rating, movieId, User.FindFirstValue(ClaimTypes.NameIdentifier)))
            {
                return NotFound();
            }

            if (Request?.GetTypedHeaders().Accept?.Any(type =>
                string.Equals(type.MediaType.Value, "application/json", StringComparison.OrdinalIgnoreCase)) == true)
            {
                var movie = await movieService.GetMovieWithId(movieId);
                if (movie is null)
                {
                    return NotFound();
                }

                return Json(new
                {
                    average = Math.Round((double)movie.Rating / movie.RatingCount),
                    count = movie.RatingCount
                });
            }

            return RedirectToAction("Details", "Movie", new { Id = movieId });
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Add()
        {
            var model = new AddMovieInputModel
            {
                Languages = await languageService.GetLanguages(),
                Countries = await countryService.GetCountries(),
                Genres = await genreService.GetGenres(),
            };

            return this.View(model);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddMovie(AddMovieInputModel model)
         {
            var languages = await languageService.GetLanguages();
            var countries = await countryService.GetCountries();
            var genres = await genreService.GetGenres();

            if (!languages.Any(x => x.Name == model.Language))
            {
                this.ModelState.AddModelError(nameof(model.Language), "Language does not exist");
            }

            if (!countries.Any(x => x.Name == model.Country))
            {
                this.ModelState.AddModelError(nameof(model.Country), "Country does not exist");
            }

            if (!genres.Any(x => x.Name == model.Genre))
            {
                this.ModelState.AddModelError(nameof(model.Genre), "Genre does not exist");
            }

            if (!string.IsNullOrWhiteSpace(model.ReleaseDate) &&
                !DateTime.TryParseExact(model.ReleaseDate, AddMovieInputModel.ReleaseDateFormat,
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            {
                ModelState.AddModelError(nameof(model.ReleaseDate), "Enter a valid release date in DD/MM/YYYY format.");
            }

            if (!ModelState.IsValid)
            {
                model.Languages = languages;
                model.Countries = countries;
                model.Genres = genres;

                return View("Add", model);
            }

            model.Creator = User.FindFirstValue(ClaimTypes.Email);

            await movieService.AddMovie(model);

            return RedirectToAction("Index", "Home");
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {

            var movie = await movieService.GetMovieWithId(id);
            if (movie is null)
            {
                return NotFound();
            }

            var userEmail = User.FindFirstValue(ClaimTypes.Email);
            if (userEmail != movie.Creator)
            {
                return RedirectToAction("Index", "Home");
            };
            
            var result = movie.ToEditModel();

            return this.View(result);
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> EditMovie(int id, EditMovieInputModel model)
        {
            var movie = await movieService.GetMovieWithId(id);
            var userEmail = User.FindFirstValue(ClaimTypes.Email);
            if (movie == null || userEmail != movie.Creator)
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                return View("Edit", model);
            }

            await movieService.EditMovieWithId(id, model);

            return RedirectToAction("Details", "Movie", new { id });
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> MyMovies()
        {
            var userName = User.FindFirstValue(ClaimTypes.Email);
            var movies = await movieService.GetAllMyMovie(userName);
            var result = (movies ?? System.Array.Empty<MovieOutputDto>()).Select(ViewModelMappings.ToViewModel).ToList();

            return View(result);
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> MyLiked()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var movies = await movieService.GetAllMyLiked(userId);
            var result = (movies ?? System.Array.Empty<MovieOutputDto>()).Select(ViewModelMappings.ToViewModel).ToList();

            return View(result);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var movie = await movieService.GetMovieWithId(id);
            var userEmail = User.FindFirstValue(ClaimTypes.Email);
            if (movie == null || userEmail != movie.Creator)
            {
                return RedirectToAction("Index", "Home");
            }

            await movieService.DeleteMovie(id);

            return RedirectToAction("Index", "Home");
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Like(int id)
        {
            var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!movieService.IsUserLiked(id, userId))
            {
                await movieService.LikeMovie(id, userId);
            }

            return RedirectToAction("Details", "Movie", new { id });
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> DisLike(int id)
        {
            var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (movieService.IsUserLiked(id, userId))
            {
                await movieService.DisLikeMovie(id, userId);
            }

            return RedirectToAction("Details", "Movie", new { id });
        }


        [Authorize]
        [HttpPost]
        public async Task<IActionResult> AddComment(int id, AddCommentInputModel model)
        {
            var movie = await movieService.GetMovieWithId(id);
            if (movie == null)
            {
                return RedirectToAction("Index", "Home");
            }

            model.MovieId = id;

            if (!ModelState.IsValid)
            {
                ViewBag.MovieTitle = movie.Title;
                return View(model);
            }

            model.UserId = User.FindFirstValue(ClaimTypes.Email);

            await commentService.AddComment(model);
            await this.movieHub.Clients.All.SendAsync("NewMessage", model.UserId, movie.Title);

            return RedirectToAction("Details", "Movie", new { id });
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> AddComment(int id)
        {
            var movie = await movieService.GetMovieWithId(id);
            if (movie == null)
            {
                return RedirectToAction("Index", "Home");
            }

            ViewBag.MovieTitle = movie.Title;

            var model = new AddCommentInputModel
            {
                MovieId = id,
                UserId = this.User.FindFirstValue(ClaimTypes.NameIdentifier)
            };
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Search(string name)
        {
            if (name == null)
            {
                return RedirectToAction("Index", "Home");
            }

            var movies = await movieService.SearchMovie(name);
            var result = (movies ?? System.Array.Empty<MovieOutputDto>()).Select(ViewModelMappings.ToViewModel).ToList();

            return View("All", result);
        }

        [HttpGet]
        public async Task<IActionResult> SearchByGenre(string genre)
        {
            var movies = await movieService.SearchMovieByGenre(genre);
            var result = (movies ?? System.Array.Empty<MovieOutputDto>()).Select(ViewModelMappings.ToViewModel).ToList();

            return View("All", result);
        }

        [HttpGet]
        public async Task<IActionResult> SearchByYear(string year)
        {
            if (!int.TryParse(year, NumberStyles.None, CultureInfo.InvariantCulture, out var releaseYear) ||
                releaseYear is < 1888 or > 9999)
            {
                ViewData["SearchError"] = "Enter a release year between 1888 and 9999.";
                return View("All", new List<MovieViewModel>());
            }

            var movies = await movieService.SearchMovieByYear(releaseYear);
            var result = (movies ?? System.Array.Empty<MovieOutputDto>()).Select(ViewModelMappings.ToViewModel).ToList();

            return View("All", result);
        }

        [HttpGet]
        public async Task<IActionResult> All()
        {

            var movies = await movieService.GetAllMovie();
            var result = (movies ?? System.Array.Empty<MovieOutputDto>()).Select(ViewModelMappings.ToViewModel).ToList();

            return this.View(result);
        }

        [HttpGet]
        public async Task<IActionResult> AllNewest()
        {

            var movies = await movieService.GetNewestAddedAllMovie();
            var result = (movies ?? System.Array.Empty<MovieOutputDto>()).Select(ViewModelMappings.ToViewModel).ToList();

            return this.View("AllNewest", result);
        }

        [HttpGet]
        public async Task<IActionResult> TopCommented()
        {

            var movies = await movieService.GetTopCommentedMovie();
            var result = (movies ?? System.Array.Empty<MovieOutputDto>()).Select(ViewModelMappings.ToViewModel).ToList();

            return this.View("AllTopCommented", result);
        }

        [HttpGet]
        public async Task<IActionResult> AllTopCommented()
        {

            var movies = await movieService.GetTopCommentedAllMovie();
            var result = (movies ?? System.Array.Empty<MovieOutputDto>()).Select(ViewModelMappings.ToViewModel).ToList();

            return this.View(result);
        }

        [HttpGet]
        public async Task<IActionResult> TopLiked()
        {

            var movies = await movieService.GetTopLikedMovie();
            var result = (movies ?? System.Array.Empty<MovieOutputDto>()).Select(ViewModelMappings.ToViewModel).ToList();

            return this.View("AllTopLiked", result);
        }

        [HttpGet]
        public async Task<IActionResult> AllTopLiked()
        {
            var movies = await movieService.GetTopLikedAllMovie();
            var result = (movies ?? System.Array.Empty<MovieOutputDto>()).Select(ViewModelMappings.ToViewModel).ToList();

            return this.View(result);
        }


    }
}
