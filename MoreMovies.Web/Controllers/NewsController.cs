using System.Linq;
using MoreMovies.Web.MappingConfiguration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoreMovies.Models;
using MoreMovies.Services.Dto.Input;
using MoreMovies.Services.Dto.Output;
using MoreMovies.Services.Interfaces;
using MoreMovies.Web.Models.News;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MoreMovies.Web.Controllers
{
    public class NewsController : Controller
    {
        private readonly INewsService newsService;

        public NewsController(INewsService newsService)
        {
            this.newsService = newsService;
        }

        [Authorize(Roles = RoleNames.Admin)]
        public IActionResult Add()
        {
            return View(new NewsAddModel());
        }

        [Authorize(Roles = RoleNames.Admin)]
        [HttpPost]
        public async Task<IActionResult> Add(NewsAddModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            await this.newsService.Add(model);

            return RedirectToAction("Index", "Home");
        }

        [Authorize(Roles = RoleNames.Admin)]
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            await newsService.Delete(id);
            return RedirectToAction("All");
        }

        [HttpGet]
        public async Task<IActionResult> All()
        {
            var news = await this.newsService.GetAllNews();
            var newsResult = (news ?? System.Array.Empty<NewsOutputDto>()).Select(ViewModelMappings.ToViewModel).ToList();

            return this.View(newsResult);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var news = await this.newsService.GetNewsWithId(id);
            if (news is null)
            {
                return NotFound();
            }

            var newsResult = news.ToViewModel();

            return this.View(newsResult);
        }
    }
}
