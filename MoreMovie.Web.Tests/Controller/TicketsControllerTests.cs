using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Moq;
using MoreMovies.Data;
using MoreMovies.Models;
using MoreMovies.Services;
using MoreMovies.Web.Controllers;
using MoreMovies.Web.Models.Cinema;
using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Xunit;

namespace MoreMovie.Web.Tests.Controller;

public sealed class TicketsControllerTests
{
    [Fact]
    public async Task SeatsReturnsNotFoundWhenScreeningHasNoSeatPlan()
    {
        await using var db = CreateContext();
        var controller = CreateController(db, Environments.Development);

        var result = await controller.Seats(99);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task SeatsRendersPlanAndEnablesDevelopmentCheckout()
    {
        await using var db = CreateContext();
        var screening = AddScreening(db);
        var controller = CreateController(db, Environments.Development);

        var result = Assert.IsType<ViewResult>(await controller.Seats(screening.Id));

        var plan = Assert.IsType<SeatReservationService.SeatPlan>(result.Model);
        Assert.Equal("Test film", plan.Movie);
        Assert.Equal(2, plan.Seats.Count);
        Assert.Equal(screening.Id, controller.ViewData["ScreeningId"]);
        Assert.True(Assert.IsType<bool>(controller.ViewData["TestCheckout"]));
    }

    [Fact]
    public async Task SeatsDisablesTestCheckoutOutsideDevelopment()
    {
        await using var db = CreateContext();
        var screening = AddScreening(db);

        var result = Assert.IsType<ViewResult>(await CreateController(db, Environments.Production).Seats(screening.Id));

        Assert.False(Assert.IsType<bool>(result.ViewData["TestCheckout"]));
    }

    [Fact]
    public async Task ReserveReturnsBadRequestForInvalidModelState()
    {
        await using var db = CreateContext();
        var controller = CreateController(db, Environments.Development);
        controller.ModelState.AddModelError("seats", "Invalid input");

        Assert.IsType<BadRequestResult>(await controller.Reserve(1, [1]));
    }

    [Fact]
    public async Task ReleaseReturnsBadRequestForInvalidModelState()
    {
        await using var db = CreateContext();
        var controller = CreateController(db, Environments.Development);
        controller.ModelState.AddModelError("reservationId", "Invalid input");

        Assert.IsType<BadRequestResult>(await controller.Release(1, Guid.NewGuid()));
    }

    [Fact]
    public async Task ConfirmIsUnavailableOutsideDevelopment()
    {
        await using var db = CreateContext();

        var result = await CreateController(db, Environments.Production).Confirm(1, Guid.NewGuid());

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task ConfirmRejectsEmptyReservationId()
    {
        await using var db = CreateContext();

        var result = await CreateController(db, Environments.Development).Confirm(1, Guid.Empty);

        Assert.IsType<BadRequestResult>(result);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static CinemaPojection AddScreening(ApplicationDbContext db)
    {
        var screening = new CinemaPojection
        {
            MovieName = "Test film", ProjectionTime = DateTime.Today.AddDays(1), Time = "20:00",
            CinemaHall = new CinemaHall { Name = "Hall" },
            Cinema = new Cinema { Name = "Cinema", UserId = "owner" }, SeatRows = 1, SeatsPerRow = 2
        };
        db.CinemaPojections.Add(screening);
        db.SaveChanges();
        return screening;
    }

    private static TicketsController CreateController(ApplicationDbContext db, string environmentName)
    {
        var environment = new Mock<IWebHostEnvironment>();
        environment.SetupGet(x => x.EnvironmentName).Returns(environmentName);
        return new TicketsController(new SeatReservationService(db, TimeProvider.System), environment.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                    {
                        new Claim(ClaimTypes.NameIdentifier, "user-1")
                    }, "test"))
                }
            }
        };
    }
}
