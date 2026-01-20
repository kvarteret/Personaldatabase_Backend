using System.Threading.Tasks;
using KvarteretBackend.Application.Services;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Controllers.Personal
{

[TestClass]
public class PersonalBildeControllerTests
{
    [TestMethod]
    public async Task GetBilde_Returns_NotFound_When_Missing()
    {
        var bildeService = new Mock<IBildeManagementService>();
        bildeService.Setup(s => s.GetPhoto(It.IsAny<int>()))
            .ReturnsAsync((Application.Services.Image?)null);

        var controller = CreateController(bildeService.Object);

        var result = await controller.GetBilde(5, false);

        Assert.IsInstanceOfType(result.Result, typeof(NotFoundObjectResult));
    }

    private static PersonalBildeController CreateController(IBildeManagementService bildeService)
    {
        var userManager = CreateUserManager();
        var authService = new Mock<IAuthorizationService>().Object;
        var loggerFactory = LoggerFactory.Create(_ => { });

        return new PersonalBildeController(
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
}
