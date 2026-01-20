using System;
using System.Threading.Tasks;
using KvarteretBackend.Application.Services;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace KvarteretBackend.Controllers.Database;

[TestClass]
public class PersonalBildeControllerTests
{
    [TestMethod]
    public async Task GetBilde_Returns_NotFound_When_Missing()
    {
        var bildeService = new Mock<IBildeManagementService>();
        bildeService.Setup(s => s.GetPhoto(It.IsAny<int>()))
            .ReturnsAsync((Services.Image?)null);

        var controller = CreateController(bildeService.Object);

        var result = await controller.GetBilde(5, false);

        Assert.IsInstanceOfType(result.Result, typeof(NotFoundObjectResult));
    }

    private static PersonalBildeController CreateController(IBildeManagementService bildeService)
    {
        var options = new DbContextOptionsBuilder<KvarteretDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new KvarteretDbContext(options);

        var userManager = CreateUserManager();
        var authService = new Mock<IAuthorizationService>().Object;
        var loggerFactory = LoggerFactory.Create(_ => { });

        return new PersonalBildeController(
            context,
            userManager,
            authService,
            loggerFactory,
            bildeService);
    }

    private static UserManager<ApplicationUser> CreateUserManager()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        return new UserManager<ApplicationUser>(
            store.Object,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null);
    }
}
