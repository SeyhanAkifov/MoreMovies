using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using MoreMovies.Models;
using MoreMovies.Services.Dto.Output;
using MoreMovies.Services.Interfaces;
using MoreMovies.Web.Controllers;
using MoreMovies.Web.Models.Administration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Xunit;

namespace MoreMovie.Web.Tests.Controller;

public sealed class AdministrationControllerTests
{
    [Fact]
    public void IndexAndCreateRoleReturnViews()
    {
        var controller = CreateController();

        Assert.IsType<ViewResult>(controller.Index());
        Assert.IsType<ViewResult>(controller.CreateRole());
    }

    [Fact]
    public void ListRolesReturnsRolesAlphabetically()
    {
        var roles = CreateRoleManager(new[] { new IdentityRole("Viewer"), new IdentityRole("Admin") });

        var result = Assert.IsType<ViewResult>(CreateController(roleManager: roles).ListRoles());

        Assert.Equal(new[] { "Admin", "Viewer" }, Assert.IsType<List<IdentityRole>>(result.Model).Select(role => role.Name));
    }

    [Fact]
    public async Task EditNewsAndComingSoonMapServiceResults()
    {
        var news = new Mock<INewsService>();
        news.Setup(service => service.GetAllNews()).ReturnsAsync(new[] { new NewsOutputDto { Id = 1, Title = "News" } });
        var comingSoon = new Mock<IComingSoonService>();
        comingSoon.Setup(service => service.GetAll()).ReturnsAsync(new[] { new ComingSoonOutputDto { Id = 2, Title = "Film" } });
        var controller = CreateController(newsService: news.Object, comingSoonService: comingSoon.Object);

        var newsResult = Assert.IsType<ViewResult>(await controller.EditNews());
        Assert.Equal("News", Assert.Single(Assert.IsType<List<MoreMovies.Web.Models.News.NewsViewModel>>(newsResult.Model)).Title);

        var filmResult = Assert.IsType<ViewResult>(await controller.EditComingSoon());
        Assert.Equal("Film", Assert.Single(Assert.IsType<List<MoreMovies.Web.Models.ComingSoonViewModel>>(filmResult.Model)).Title);
    }

    [Fact]
    public async Task DeleteActionsInvokeServicesAndRedirectToList()
    {
        var news = new Mock<INewsService>();
        var comingSoon = new Mock<IComingSoonService>();
        var controller = CreateController(newsService: news.Object, comingSoonService: comingSoon.Object);

        var newsResult = Assert.IsType<RedirectToActionResult>(await controller.DeleteNews(3));
        var filmResult = Assert.IsType<RedirectToActionResult>(await controller.DeleteComingSoon(4));

        Assert.Equal("EditNews", newsResult.ActionName);
        Assert.Equal("EditComingSoon", filmResult.ActionName);
        news.Verify(service => service.Delete(3), Times.Once);
        comingSoon.Verify(service => service.Delete(4), Times.Once);
    }

    [Fact]
    public async Task AllMapsUsersToProfileModels()
    {
        var users = new Mock<IUserService>();
        users.Setup(service => service.GetAll()).ReturnsAsync(new[] { new IdentityUser { Id = "u1", Email = "a@example.test" } });

        var result = Assert.IsType<ViewResult>(await CreateController(userService: users.Object).All());

        var profile = Assert.Single(Assert.IsType<List<MyProfileViewModel>>(result.Model));
        Assert.Equal("u1", profile.Id);
        Assert.Equal("a@example.test", profile.Email);
    }

    [Fact]
    public async Task EditRolesGetReturnsNotFoundForUnknownRole()
    {
        var roles = CreateRoleManager();

        Assert.IsType<NotFoundResult>(await CreateController(roleManager: roles).EditRoles("missing"));
    }

    [Fact]
    public async Task EditRolesGetReturnsRoleAndSortedMembers()
    {
        var roles = CreateRoleManager();
        var role = new IdentityRole("Support") { Id = "role-1" };
        roles.Setup(manager => manager.FindByIdAsync("role-1")).ReturnsAsync(role);
        var users = CreateUserManager();
        users.Setup(manager => manager.GetUsersInRoleAsync("Support")).ReturnsAsync(new List<IdentityUser>
        {
            new() { Id = "u2", UserName = "zeta" }, new() { Id = "u1", UserName = "alpha" }
        });

        var result = Assert.IsType<ViewResult>(await CreateController(users, roles).EditRoles("role-1"));

        var model = Assert.IsType<EditRoleViewModel>(result.Model);
        Assert.Equal("role-1", model.RoleId);
        Assert.Equal("Support", model.RoleName);
        Assert.False(model.NameLocked);
        Assert.Equal(new[] { "alpha", "zeta" }, model.Users);
    }

    [Fact]
    public async Task EditRolesPostRejectsUnknownAndBuiltInRoles()
    {
        var roles = CreateRoleManager();
        var controller = CreateController(roleManager: roles);
        Assert.IsType<NotFoundResult>(await controller.EditRoles(new EditRoleViewModel { RoleId = "missing", RoleName = "New" }));

        roles.Setup(manager => manager.FindByIdAsync("admin")).ReturnsAsync(new IdentityRole(RoleNames.Admin) { Id = "admin" });
        Assert.IsType<BadRequestObjectResult>(await controller.EditRoles(new EditRoleViewModel { RoleId = "admin", RoleName = "Root" }));
    }

    [Fact]
    public async Task EditRolesPostUpdatesCustomRole()
    {
        var roles = CreateRoleManager();
        var role = new IdentityRole("Support") { Id = "role-1" };
        roles.Setup(manager => manager.FindByIdAsync("role-1")).ReturnsAsync(role);
        roles.Setup(manager => manager.UpdateAsync(role)).ReturnsAsync(IdentityResult.Success);
        var users = CreateUserManager();
        users.Setup(manager => manager.GetUsersInRoleAsync("Support")).ReturnsAsync(new List<IdentityUser>());

        var result = Assert.IsType<RedirectToActionResult>(await CreateController(users, roles)
            .EditRoles(new EditRoleViewModel { RoleId = "role-1", RoleName = "Moderators" }));

        Assert.Equal("ListRoles", result.ActionName);
        Assert.Equal("Moderators", role.Name);
    }

    [Fact]
    public async Task EditUsersInRoleProtectsCurrentAdminFromRemoval()
    {
        var roles = CreateRoleManager();
        roles.Setup(manager => manager.FindByIdAsync("admin")).ReturnsAsync(new IdentityRole(RoleNames.Admin) { Id = "admin" });
        var controller = CreateController(roleManager: roles);

        var result = await controller.EditUsersInRole(new List<UserRoleViewModel>
        {
            new() { UserId = "admin-user", IsSelected = false }
        }, "admin");

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task EditUsersInRoleAddsSelectedUserAndSkipsMissingUser()
    {
        var roles = CreateRoleManager();
        roles.Setup(manager => manager.FindByIdAsync("role-1")).ReturnsAsync(new IdentityRole("Support") { Id = "role-1" });
        var users = CreateUserManager();
        var user = new IdentityUser { Id = "u1", UserName = "member" };
        users.Setup(manager => manager.FindByIdAsync("u1")).ReturnsAsync(user);
        users.Setup(manager => manager.FindByIdAsync("missing")).ReturnsAsync((IdentityUser)null);
        users.Setup(manager => manager.IsInRoleAsync(user, "Support")).ReturnsAsync(false);
        users.Setup(manager => manager.AddToRoleAsync(user, "Support")).ReturnsAsync(IdentityResult.Success);

        var result = Assert.IsType<RedirectToActionResult>(await CreateController(users, roles).EditUsersInRole(new List<UserRoleViewModel>
        {
            new() { UserId = "u1", IsSelected = true }, new() { UserId = "missing", IsSelected = true }
        }, "role-1"));

        Assert.Equal("EditRoles", result.ActionName);
        users.Verify(manager => manager.AddToRoleAsync(user, "Support"), Times.Once);
    }

    [Fact]
    public async Task EditUsersInRoleReturnsNotFoundOrBadRequestForInvalidChanges()
    {
        var roles = CreateRoleManager();
        var users = CreateUserManager();
        var controller = CreateController(users, roles);
        Assert.IsType<NotFoundResult>(await controller.EditUsersInRole(new List<UserRoleViewModel>(), "missing"));

        roles.Setup(manager => manager.FindByIdAsync("role-1")).ReturnsAsync(new IdentityRole("Support") { Id = "role-1" });
        var user = new IdentityUser { Id = "u1" };
        users.Setup(manager => manager.FindByIdAsync("u1")).ReturnsAsync(user);
        users.Setup(manager => manager.IsInRoleAsync(user, "Support")).ReturnsAsync(false);
        users.Setup(manager => manager.AddToRoleAsync(user, "Support")).ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "failed" }));

        Assert.IsType<BadRequestObjectResult>(await controller.EditUsersInRole(new List<UserRoleViewModel>
        {
            new() { UserId = "u1", IsSelected = true }
        }, "role-1"));
    }

    [Fact]
    public async Task CreateRoleCreatesRoleAndRedirectsHome()
    {
        var roles = CreateRoleManager();
        roles.Setup(manager => manager.CreateAsync(It.IsAny<IdentityRole>())).ReturnsAsync(IdentityResult.Success);

        var result = Assert.IsType<RedirectToActionResult>(await CreateController(roleManager: roles)
            .CreateRole(new CreateRoleViewModel { RoleName = "Support" }));

        Assert.Equal("index", result.ActionName);
        Assert.Equal("home", result.ControllerName);
        roles.Verify(manager => manager.CreateAsync(It.Is<IdentityRole>(role => role.Name == "Support")), Times.Once);
    }

    [Fact]
    public async Task DeleteUserRejectsSelfAndRedirectsWhenUserIsMissing()
    {
        var users = CreateUserManager();
        users.Setup(manager => manager.FindByIdAsync("missing")).ReturnsAsync((IdentityUser)null);
        var controller = CreateController(users);

        Assert.IsType<BadRequestObjectResult>(await controller.DeleteUser("admin-user"));
        var result = Assert.IsType<RedirectToActionResult>(await controller.DeleteUser("missing"));
        Assert.Equal("All", result.ActionName);
    }

    private static AdministrationController CreateController(
        Mock<UserManager<IdentityUser>> users = null,
        Mock<RoleManager<IdentityRole>> roleManager = null,
        INewsService newsService = null,
        IComingSoonService comingSoonService = null,
        IUserService userService = null)
    {
        users ??= CreateUserManager();
        roleManager ??= CreateRoleManager();
        var controller = new AdministrationController(users.Object, roleManager.Object,
            newsService ?? Mock.Of<INewsService>(), comingSoonService ?? Mock.Of<IComingSoonService>(), userService ?? Mock.Of<IUserService>())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                    {
                        new Claim(ClaimTypes.NameIdentifier, "admin-user")
                    }, "test"))
                }
            }
        };
        return controller;
    }

    private static Mock<UserManager<IdentityUser>> CreateUserManager()
    {
        var store = new Mock<IUserStore<IdentityUser>>();
        return new Mock<UserManager<IdentityUser>>(
            store.Object, Options.Create(new IdentityOptions()), new PasswordHasher<IdentityUser>(),
            Array.Empty<IUserValidator<IdentityUser>>(), Array.Empty<IPasswordValidator<IdentityUser>>(),
            new UpperInvariantLookupNormalizer(), new IdentityErrorDescriber(),
            new ServiceCollection().BuildServiceProvider(), NullLogger<UserManager<IdentityUser>>.Instance);
    }

    private static Mock<RoleManager<IdentityRole>> CreateRoleManager(IEnumerable<IdentityRole> roles = null)
    {
        var store = new Mock<IRoleStore<IdentityRole>>();
        var manager = new Mock<RoleManager<IdentityRole>>(
            store.Object, Array.Empty<IRoleValidator<IdentityRole>>(), new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(), NullLogger<RoleManager<IdentityRole>>.Instance);
        manager.SetupGet(x => x.Roles).Returns((roles ?? Array.Empty<IdentityRole>()).AsQueryable());
        return manager;
    }
}
