using Intercon.Application.Abstractions;
using Intercon.Application.BusinessesManagement.DeleteBusiness;
using Intercon.Application.UsersManagement.AdminDeleteUser;
using Intercon.Domain.Entities;
using Intercon.Domain.Enums;
using NSubstitute;

namespace Intercon.Application.UnitTests.BusinessManagement;

public class DeleteBusinessReportsTests
{
    private readonly IBusinessRepository _businesses = Substitute.For<IBusinessRepository>();
    private readonly IReportRepository _reports = Substitute.For<IReportRepository>();
    private readonly IBlobStorage _blobs = Substitute.For<IBlobStorage>();
    private readonly INotifier _notifier = Substitute.For<INotifier>();

    public DeleteBusinessReportsTests()
    {
        _businesses.DeleteBusinessAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(new List<string>());
    }

    [Theory]
    [InlineData(7, false, null)]
    [InlineData(9, true, 9)]
    public async Task DeleteBusiness_ClosesAllReportsOfTheBusiness_BeforeDeletingIt(int actorId, bool isAdmin, int? resolvedBy)
    {
        _businesses.GetBusinessByIdAsync(3, Arg.Any<CancellationToken>())
            .Returns(new Business { Id = 3, OwnerId = 7, Title = "B" });
        var handler = new DeleteBusinessCommandHandler(_businesses, _reports, _blobs, _notifier);

        await handler.Handle(new DeleteBusinessCommand(3, actorId, isAdmin), default);

        // Comment reports can only be matched through the business while its comments still exist.
        Received.InOrder(() =>
        {
            _reports.CloseOpenForBusinessAsync(3, ReportResolution.ContentDeleted, resolvedBy, Arg.Any<CancellationToken>());
            _businesses.DeleteBusinessAsync(3, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task AdminDeleteUser_ClosesReportsOfEveryBusinessTheUserOwned()
    {
        var users = Substitute.For<IUserRepository>();
        users.GetUserByIdAsync(5, Arg.Any<CancellationToken>()).Returns(new User { Id = 5 });
        _businesses.GetBusinessesByUserIdAsync(5, Arg.Any<CancellationToken>())
            .Returns(new List<Business> { new() { Id = 11 }, new() { Id = 12 } });
        var handler = new AdminDeleteUserCommandHandler(users, _businesses, _reports, _blobs);

        await handler.Handle(new AdminDeleteUserCommand(1, 5), default);

        foreach (var id in new[] { 11, 12 })
        {
            Received.InOrder(() =>
            {
                _reports.CloseOpenForBusinessAsync(id, ReportResolution.ContentDeleted, 1, Arg.Any<CancellationToken>());
                _businesses.DeleteBusinessAsync(id, Arg.Any<CancellationToken>());
            });
        }
    }
}
