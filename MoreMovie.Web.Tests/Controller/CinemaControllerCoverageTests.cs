using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using MoreMovies.Services.Dto.Input;
using MoreMovies.Services.Dto.Output;
using MoreMovies.Services.Interfaces;
using MoreMovies.Web.Controllers;
using MoreMovies.Web.Models.Cinema;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Xunit;

namespace MoreMovie.Web.Tests.Controller;

public sealed class CinemaControllerCoverageTests
{
    [Fact]
    public void InCinemaUsesRequestedCinemaAndDate()
    {
        var service = new Mock<ICinemaService>();
        service.Setup(x => x.GetCinemaNames()).Returns(new List<string> { "Alpha", "Beta" });
        service.Setup(x => x.GetAll("Beta", "user-1")).Returns(new List<CinemaProjectionOutputDto>());
        var controller = CreateController(service.Object);
        var start = new DateOnly(2026, 12, 1);

        var result = Assert.IsType<ViewResult>(controller.InCinema("Beta", start));
        var model = Assert.IsType<InCinemaViewModel>(result.Model);

        Assert.Equal("Beta", model.SelectedCinema);
        Assert.Equal(start, model.StartDate);
        service.Verify(x => x.GetAll("Beta", "user-1"), Times.Once);
    }

    [Fact]
    public void InCinemaFallsBackToFirstCinemaAndTodayForInvalidInputs()
    {
        var service = new Mock<ICinemaService>();
        service.Setup(x => x.GetCinemaNames()).Returns(new List<string> { "Alpha", "Beta" });
        service.Setup(x => x.GetAll("Alpha", "user-1")).Returns((ICollection<CinemaProjectionOutputDto>)null);

        var model = Assert.IsType<InCinemaViewModel>(Assert.IsType<ViewResult>(
            CreateController(service.Object).InCinema("Unknown", new DateOnly(1800, 1, 1))).Model);

        Assert.Equal("Alpha", model.SelectedCinema);
        Assert.Equal(DateOnly.FromDateTime(DateTime.Today), model.StartDate);
        Assert.Empty(model.Projections);
    }

    [Fact]
    public void BecomeReturnsView()
    {
        var result = new CinemaController(Mock.Of<ICinemaService>()).Become();
        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task AddCinemaReturnsFormWhenModelStateIsInvalid()
    {
        var service = new Mock<ICinemaService>();
        var controller = CreateController(service.Object);
        controller.ModelState.AddModelError("CinemaName", "Required");
        var model = new CinemaInputDto { CinemaName = "  Alpha  " };

        var result = Assert.IsType<ViewResult>(await controller.AddCinema(model));

        Assert.Equal("Become", result.ViewName);
        Assert.Same(model, result.Model);
        service.Verify(x => x.AddCinema(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task AddCinemaTrimsNameAndRedirectsToAddScreening()
    {
        var service = new Mock<ICinemaService>();
        var controller = CreateController(service.Object);

        var result = Assert.IsType<RedirectToActionResult>(await controller.AddCinema(new CinemaInputDto { CinemaName = "  Alpha  " }));

        Assert.Equal("Add", result.ActionName);
        service.Verify(x => x.AddCinema("Alpha", "owner@example.test"), Times.Once);
    }

    [Fact]
    public void AddScreeningFormUsesCurrentUserAndListsTheirCinemas()
    {
        var service = new Mock<ICinemaService>();
        service.Setup(x => x.GetCinema("owner@example.test")).Returns(new List<string> { "Alpha" });
        var controller = CreateController(service.Object);

        var result = Assert.IsType<ViewResult>(controller.Add());

        Assert.Equal(DateTime.Today, Assert.IsType<CinemaProjectionInputDto>(result.Model).ProjectionTime);
        Assert.Equal(new[] { "Alpha" }, Assert.IsType<List<string>>(controller.ViewBag.Names));
    }

    [Fact]
    public async Task AddScreeningReturnsFormForInvalidDimensionsDateAndTime()
    {
        var service = new Mock<ICinemaService>();
        service.Setup(x => x.GetCinema("owner@example.test")).Returns(new List<string> { "Alpha" });
        var controller = CreateController(service.Object);
        var model = ValidProjection();
        model.SeatRows = 2;
        model.SeatsPerRow = 0;
        model.ProjectionTime = new DateTime(1800, 1, 1);
        model.Time = "25:90";

        var result = Assert.IsType<ViewResult>(await controller.Add(model));

        Assert.Same(model, result.Model);
        Assert.False(controller.ModelState.IsValid);
        Assert.Contains(nameof(model.SeatsPerRow), controller.ModelState.Keys);
        Assert.Contains(nameof(model.ProjectionTime), controller.ModelState.Keys);
        Assert.Contains(nameof(model.Time), controller.ModelState.Keys);
        service.Verify(x => x.Add(It.IsAny<CinemaProjectionInputDto>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task AddScreeningReturnsNotFoundWhenCinemaIsNotOwned()
    {
        var service = new Mock<ICinemaService>();
        service.Setup(x => x.Add(It.IsAny<CinemaProjectionInputDto>(), "user-1")).ReturnsAsync(false);

        var result = await CreateController(service.Object).Add(ValidProjection());

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task AddScreeningSavesAndRedirectsWithCinemaAndDate()
    {
        var service = new Mock<ICinemaService>();
        service.Setup(x => x.Add(It.IsAny<CinemaProjectionInputDto>(), "user-1")).ReturnsAsync(true);
        var model = ValidProjection();

        var result = Assert.IsType<RedirectToActionResult>(await CreateController(service.Object).Add(model));

        Assert.Equal("InCinema", result.ActionName);
        Assert.Equal("Alpha", result.RouteValues["cinemaName"]);
        Assert.Equal("2026-12-13", result.RouteValues["start"]);
        service.Verify(x => x.Add(model, "user-1"), Times.Once);
    }

    [Fact]
    public async Task CancelReturnsNotFoundWhenScreeningIsNotOwned()
    {
        var service = new Mock<ICinemaService>();
        service.Setup(x => x.CancelAsync(42, "user-1")).ReturnsAsync(false);

        var result = await CreateController(service.Object).Cancel(42, "Alpha", "2026-12-13");

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task CancelRedirectsToSelectedCinemaAndDate()
    {
        var service = new Mock<ICinemaService>();
        service.Setup(x => x.CancelAsync(42, "user-1")).ReturnsAsync(true);

        var result = Assert.IsType<RedirectToActionResult>(await CreateController(service.Object)
            .Cancel(42, "Alpha", "2026-12-13"));

        Assert.Equal("InCinema", result.ActionName);
        Assert.Equal("Alpha", result.RouteValues["cinemaName"]);
        Assert.Equal("2026-12-13", result.RouteValues["start"]);
    }

    private static CinemaController CreateController(ICinemaService service)
    {
        var controller = new CinemaController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = Principal() }
            }
        };
        return controller;
    }

    private static ClaimsPrincipal Principal() => new(new ClaimsIdentity(new[]
    {
        new Claim(ClaimTypes.Name, "owner@example.test"),
        new Claim(ClaimTypes.NameIdentifier, "user-1")
    }, "test"));

    private static CinemaProjectionInputDto ValidProjection() => new()
    {
        CinemaName = "Alpha", CinemaHallName = "Hall 1", MovieName = "Film",
        ProjectionTime = new DateTime(2026, 12, 13), Time = "20:30", SeatRows = 2, SeatsPerRow = 5
    };
}

public sealed class UserControllerCoverageTests
{
    [Fact]
    public void IndexReturnsView()
    {
        Assert.IsType<ViewResult>(new UserController(Mock.Of<IUserService>()).Index());
    }

    [Fact]
    public void BecomeReturnsView()
    {
        Assert.IsType<ViewResult>(new UserController(Mock.Of<IUserService>()).Become());
    }

    [Fact]
    public async Task BecomeConfirmedPromotesCurrentUserAndRedirectsHome()
    {
        var service = new Mock<IUserService>();
        var controller = new UserController(service.Object)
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

        var result = Assert.IsType<RedirectToActionResult>(await controller.BecomeConfirmed());

        Assert.Equal("Index", result.ActionName);
        Assert.Equal("Home", result.ControllerName);
        service.Verify(x => x.Become("user-1"), Times.Once);
    }
}
