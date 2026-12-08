using CookBookApp.Core.Common;
using CookBookApp.Core.Services;
using CookBookApp.DTOs.User;
using CookBookApp.GCommon.Common;
using CookBookApp.GCommon.Enums;
using CookBookApp.Models;
using Microsoft.AspNetCore.Identity;
using MockQueryable;
using Moq;

using static CookBookApp.GCommon.Constants.ApplicationConstants.PageSize;
using static CookBookApp.GCommon.Constants.Roles;

namespace CookBookApp.Tests;

[TestFixture]
public class UserServiceTests
{
    private Mock<UserManager<ApplicationUser>> _userManagerMock = null!;
    private UserService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _userManagerMock = CreateUserManagerMock();
        _service = new UserService(_userManagerMock.Object);
    }

    private static Mock<UserManager<ApplicationUser>> CreateUserManagerMock()
    {
        Mock<IUserStore<ApplicationUser>> store = new();
        return new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
    }

    private void SetupUsersAndAdmins(List<ApplicationUser> users, params string[] adminIds)
    {
        HashSet<string> adminSet = adminIds.ToHashSet();
        List<ApplicationUser> admins = users.Where(u => adminSet.Contains(u.Id)).ToList();

        _userManagerMock
            .Setup(u => u.Users)
            .Returns(users.BuildMock());

        _userManagerMock
            .Setup(u => u.GetUsersInRoleAsync(Administrator))
            .ReturnsAsync(admins);

        _userManagerMock
            .Setup(u => u.IsInRoleAsync(It.IsAny<ApplicationUser>(), Administrator))
            .ReturnsAsync((ApplicationUser user, string _) => adminSet.Contains(user.Id));
    }

    #region GetUserForIndexAsync

    [Test]
    public async Task GetUserForIndexAsync_OrdersByUserNamePaginatesAndSetsAdminFlag()
    {
        int totalUsers = UserPageSize + 2;
        List<ApplicationUser> users = Enumerable.Range(1, totalUsers)
            .Reverse()
            .Select(i => new ApplicationUser
            {
                Id = $"id-{i:D3}",
                UserName = $"user-{i:D3}@test.com"
            })
            .ToList();

        SetupUsersAndAdmins(users, "id-001");

        PaginationResult<UserIndexModel> page1 = await _service.GetUserForIndexAsync(1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page1.CurrentPage, Is.EqualTo(1));
            Assert.That(page1.TotalPages, Is.EqualTo(2));
            Assert.That(page1.Values, Has.Length.EqualTo(UserPageSize));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page1.Values[0].Id, Is.EqualTo("id-001"));
            Assert.That(page1.Values[0].UserName, Is.EqualTo("user-001@test.com"));
            Assert.That(page1.Values[0].IsAdmin, Is.True);
            Assert.That(page1.Values[1].Id, Is.EqualTo("id-002"));
            Assert.That(page1.Values[1].IsAdmin, Is.False);
        }
    }

    [Test]
    public async Task GetUserForIndexAsync_ReturnsRemainingItemsOnSecondPage()
    {
        int totalUsers = UserPageSize + 2;
        List<ApplicationUser> users = Enumerable.Range(1, totalUsers)
            .Select(i => new ApplicationUser
            {
                Id = $"id-{i:D3}",
                UserName = $"user-{i:D3}@test.com"
            })
            .ToList();

        SetupUsersAndAdmins(users);

        PaginationResult<UserIndexModel> page2 = await _service.GetUserForIndexAsync(2);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page2.CurrentPage, Is.EqualTo(2));
            Assert.That(page2.Values, Has.Length.EqualTo(2));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page2.Values[0].Id, Is.EqualTo($"id-{UserPageSize + 1:D3}"));
            Assert.That(page2.Values[1].Id, Is.EqualTo($"id-{UserPageSize + 2:D3}"));
        }
    }

    [Test]
    public async Task GetUserForIndexAsync_UsesFallbackLabel_WhenUserNameIsNull()
    {
        List<ApplicationUser> users = new()
        {
            new ApplicationUser { Id = "id-1", UserName = null }
        };

        SetupUsersAndAdmins(users);

        PaginationResult<UserIndexModel> result = await _service.GetUserForIndexAsync(1);

        Assert.That(result.Values, Has.Length.EqualTo(1));
        Assert.That(result.Values[0].UserName, Is.EqualTo("N/A"));
    }

    [Test]
    public async Task GetUserForIndexAsync_ClampsNonPositivePageNumberToOne()
    {
        List<ApplicationUser> users = new()
        {
            new ApplicationUser { Id = "id-1", UserName = "alice@test.com" }
        };

        SetupUsersAndAdmins(users);

        PaginationResult<UserIndexModel> result = await _service.GetUserForIndexAsync(0);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.CurrentPage, Is.EqualTo(1));
            Assert.That(result.Values, Has.Length.EqualTo(1));
        }
    }

    #endregion

    #region PromoteUserAsync

    [Test]
    public async Task PromoteUserAsync_ReturnsNotFound_WhenUserDoesNotExist()
    {
        _userManagerMock
            .Setup(u => u.FindByIdAsync("missing-id"))
            .ReturnsAsync((ApplicationUser?)null);

        ModelResponse result = await _service.PromoteUserAsync("missing-id");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.NotFound));
        _userManagerMock.Verify(u => u.AddToRoleAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task PromoteUserAsync_ReturnsInvalidOperation_WhenUserIsAlreadyAdmin()
    {
        ApplicationUser user = new() { Id = "admin-1", UserName = "admin@test.com" };
        _userManagerMock.Setup(u => u.FindByIdAsync("admin-1")).ReturnsAsync(user);
        _userManagerMock.Setup(u => u.IsInRoleAsync(user, Administrator)).ReturnsAsync(true);

        ModelResponse result = await _service.PromoteUserAsync("admin-1");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.InvalidOperation));
        _userManagerMock.Verify(u => u.AddToRoleAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
        _userManagerMock.Verify(u => u.RemoveFromRoleAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task PromoteUserAsync_AddsAdminRoleAndRemovesUserRole_WhenValid()
    {
        ApplicationUser user = new() { Id = "user-1", UserName = "user@test.com" };
        _userManagerMock.Setup(u => u.FindByIdAsync("user-1")).ReturnsAsync(user);
        _userManagerMock.Setup(u => u.IsInRoleAsync(user, Administrator)).ReturnsAsync(false);
        _userManagerMock.Setup(u => u.AddToRoleAsync(user, Administrator)).ReturnsAsync(IdentityResult.Success);
        _userManagerMock.Setup(u => u.RemoveFromRoleAsync(user, User)).ReturnsAsync(IdentityResult.Success);

        ModelResponse result = await _service.PromoteUserAsync("user-1");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.Success));
        _userManagerMock.Verify(u => u.AddToRoleAsync(user, Administrator), Times.Once);
        _userManagerMock.Verify(u => u.RemoveFromRoleAsync(user, User), Times.Once);
    }

    #endregion

    #region DemoteUserAsync

    [Test]
    public async Task DemoteUserAsync_ReturnsNotFound_WhenUserDoesNotExist()
    {
        _userManagerMock
            .Setup(u => u.FindByIdAsync("missing-id"))
            .ReturnsAsync((ApplicationUser?)null);

        ModelResponse result = await _service.DemoteUserAsync("missing-id", "current-admin");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.NotFound));
        _userManagerMock.Verify(u => u.RemoveFromRoleAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task DemoteUserAsync_ReturnsInvalidOperation_WhenAdminTriesToDemoteSelf()
    {
        ApplicationUser currentAdmin = new() { Id = "admin-1", UserName = "admin@test.com" };
        _userManagerMock.Setup(u => u.FindByIdAsync("admin-1")).ReturnsAsync(currentAdmin);

        ModelResponse result = await _service.DemoteUserAsync("admin-1", "admin-1");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.InvalidOperation));
        _userManagerMock.Verify(u => u.RemoveFromRoleAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task DemoteUserAsync_ReturnsInvalidOperation_WhenTargetUserIsNotAdmin()
    {
        ApplicationUser regularUser = new() { Id = "user-1", UserName = "user@test.com" };
        _userManagerMock.Setup(u => u.FindByIdAsync("user-1")).ReturnsAsync(regularUser);
        _userManagerMock.Setup(u => u.IsInRoleAsync(regularUser, Administrator)).ReturnsAsync(false);

        ModelResponse result = await _service.DemoteUserAsync("user-1", "admin-1");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.InvalidOperation));
        _userManagerMock.Verify(u => u.RemoveFromRoleAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
        _userManagerMock.Verify(u => u.AddToRoleAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task DemoteUserAsync_RemovesAdminRoleAndAddsUserRole_WhenValid()
    {
        ApplicationUser targetAdmin = new() { Id = "admin-2", UserName = "admin2@test.com" };
        _userManagerMock.Setup(u => u.FindByIdAsync("admin-2")).ReturnsAsync(targetAdmin);
        _userManagerMock.Setup(u => u.IsInRoleAsync(targetAdmin, Administrator)).ReturnsAsync(true);
        _userManagerMock.Setup(u => u.RemoveFromRoleAsync(targetAdmin, Administrator)).ReturnsAsync(IdentityResult.Success);
        _userManagerMock.Setup(u => u.AddToRoleAsync(targetAdmin, User)).ReturnsAsync(IdentityResult.Success);

        ModelResponse result = await _service.DemoteUserAsync("admin-2", "admin-1");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.Success));
        _userManagerMock.Verify(u => u.RemoveFromRoleAsync(targetAdmin, Administrator), Times.Once);
        _userManagerMock.Verify(u => u.AddToRoleAsync(targetAdmin, User), Times.Once);
    }

    #endregion
}
