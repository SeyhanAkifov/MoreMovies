using Microsoft.AspNetCore.Mvc;
using Moq;
using MoreMovies.Services.Interfaces;
using MoreMovies.Web.Controllers;
using System.Threading.Tasks;
using Xunit;

namespace MoreMovie.Web.Tests.Controller;

public sealed class MissingDetailsControllerTests
{
    [Fact]
    public async Task NewsDetailsReturnsNotFoundWhenArticleDoesNotExist()
    {
        var news = new Mock<INewsService>();
        news.Setup(service => service.GetNewsWithId(99)).ReturnsAsync((MoreMovies.Services.Dto.Output.NewsOutputDto)null);

        var result = await new NewsController(news.Object).Details(99);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task ComingSoonDetailsReturnsNotFoundWhenMovieDoesNotExist()
    {
        var comingSoon = new Mock<IComingSoonService>();
        comingSoon.Setup(service => service.GetWithId(99)).ReturnsAsync((MoreMovies.Services.Dto.Output.ComingSoonOutputDto)null);

        var result = await new ComingSoonController(comingSoon.Object).Details(99);

        Assert.IsType<NotFoundResult>(result);
    }
}
