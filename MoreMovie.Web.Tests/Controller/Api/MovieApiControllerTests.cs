using Microsoft.AspNetCore.Mvc;
using Moq;
using MoreMovies.Services.Dto.Output;
using MoreMovies.Services.Interfaces;
using MoreMovies.Web.Controllers.Api;
using MoreMovies.Web.Models.Movie;
using System.Threading.Tasks;
using Xunit;

namespace MoreMovie.Web.Tests.Controller.Api
{
    public class MovieApiControllerTests
    {
        private readonly Mock<IMovieService> service;
        private readonly DetailsApiController controller;

        public MovieApiControllerTests()
        {
            this.service = new Mock<IMovieService>();
            this.controller = new DetailsApiController(this.service.Object);
        }

       

        [Fact]
        public async Task ReturnCorrectRequest()
        {
            service.Setup(item => item.GetDetails(1)).ReturnsAsync(new DetailsOutputDto());

            IActionResult result = await controller.GetDetails(1);

            Assert.IsType<OkObjectResult>(result);

           
        }

        [Fact]
        public async Task ReturnNotFoundForMissingMovie()
        {
            service.Setup(item => item.GetDetails(2)).ReturnsAsync((DetailsOutputDto)null);

            var result = await controller.GetDetails(2);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task ReturnBadRequest()
        {

            IActionResult result = await controller.GetDetails(0);

            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);

            Assert.Equal("Invalid request for id 0", badRequestResult.Value);
        }
    }
}
