using Moq;
using Vk.Dbp.AccountModule.Services;
using Vk.Dbp.AccountModule.ViewModels;
using Vk.Dbp.Contracts.Services;
using Xunit;

namespace Vk.Dbp.Tests.Unit.ViewModels;

public sealed class UiFeedbackIntegrationTests
{
    [Fact]
    public void RoleEditor_EmptyName_UsesInjectedWarningAndDoesNotWrite()
    {
        var roles = new Mock<IRoleService>(MockBehavior.Strict);
        var feedback = new Mock<IUiFeedbackService>();
        var vm = new RoleEditDialogViewModel(roles.Object, feedback.Object);

        vm.ConfirmCommand.Execute();

        feedback.Verify(f => f.Show("角色名称不能为空!", UiFeedbackKind.Warning), Times.Once);
        roles.VerifyNoOtherCalls();
    }

    [Fact]
    public void OrganizationEditor_EmptyName_UsesInjectedWarningAndDoesNotWrite()
    {
        var organizations = new Mock<IOrganizationService>(MockBehavior.Strict);
        var users = new Mock<IUserService>(MockBehavior.Strict);
        var feedback = new Mock<IUiFeedbackService>();
        var vm = new OrganizationManagementViewModel(organizations.Object, users.Object, feedback.Object);

        vm.AddRootOrganizationCommand.Execute();

        feedback.Verify(f => f.Show("请输入组织名称！", UiFeedbackKind.Warning), Times.Once);
        organizations.VerifyNoOtherCalls();
        users.VerifyNoOtherCalls();
    }
}
