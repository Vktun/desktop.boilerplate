using System;
using System.Collections.Generic;
using Dabp.Infrastructure.Entities;
using Moq;
using Prism.Navigation.Regions;
using Vk.Dbp.AccountModule.Services;
using Vk.Dbp.AccountModule.ViewModels;
using Vk.Dbp.Contracts.Constants;
using Vk.Dbp.Contracts.Services;
using Vk.Dbp.Services.Alarm;
using Vk.Dbp.Services.Audit;
using Vk.Dbp.Services.Session;
using Xunit;

namespace Vk.Dbp.Tests.Unit.ViewModels;

public sealed class EditorNavigationGuardTests
{
    private static UserSession LoggedIn()
    {
        var session = new UserSession();
        session.Login(1, "operator", "Operator", "", "");
        return session;
    }

    private static bool CanLeave(IConfirmNavigationRequest editor, string target = ViewNames.Dashboard)
    {
        bool? result = null;
        editor.ConfirmNavigationRequest(new NavigationContext(null!, new Uri(target, UriKind.Relative)), value => result = value);
        Assert.NotNull(result);
        return result!.Value;
    }

    [Fact]
    public void PermissionEditor_RequiresExplicitSaveOrCancel()
    {
        var service = new Mock<IPermissionService>(MockBehavior.Strict);
        var feedback = new Mock<IUiFeedbackService>();
        var editor = new PermissionManagementViewModel(service.Object, Mock.Of<IAuditLogService>(), LoggedIn(), feedback.Object);
        editor.AddPermissionCommand.Execute();
        Assert.False(CanLeave(editor));
        Assert.True(editor.IsDialogOpen);
        Assert.NotNull(editor.EditingPermission);
        feedback.Verify(f => f.Show(It.IsAny<string>(), UiFeedbackKind.Warning), Times.Once);
        editor.CancelDialogCommand.Execute();
        Assert.True(CanLeave(editor));
        editor.IsLoading = true;
        Assert.False(CanLeave(editor));
        service.VerifyNoOtherCalls();
    }

    [Fact]
    public void PermissionEditor_LogoutDoesNotTrapUserInDraft()
    {
        var session = LoggedIn();
        var editor = new PermissionManagementViewModel(Mock.Of<IPermissionService>(), Mock.Of<IAuditLogService>(), session, Mock.Of<IUiFeedbackService>());
        editor.AddPermissionCommand.Execute();
        session.Logout();
        Assert.True(CanLeave(editor, ViewNames.LoginView));
        Assert.False(editor.IsDialogOpen);
        Assert.Null(editor.EditingPermission);
    }

    [Fact]
    public void AlarmEditor_RequiresExplicitSaveOrCancel()
    {
        var service = new Mock<IAlarmConfigService>();
        service.Setup(s => s.GetAlarmConfigsAsync()).ReturnsAsync(new List<AlarmConfig>());
        var feedback = new Mock<IUiFeedbackService>();
        var editor = new AlarmConfigViewModel(service.Object, LoggedIn(), feedback.Object);
        editor.AddCommand.Execute();
        Assert.False(CanLeave(editor));
        Assert.True(editor.IsEditing);
        Assert.NotNull(editor.EditingConfig);
        feedback.Verify(f => f.Show(It.IsAny<string>(), UiFeedbackKind.Warning), Times.Once);
        editor.CancelCommand.Execute();
        Assert.True(CanLeave(editor));
        service.Verify(s => s.SaveAlarmConfigAsync(It.IsAny<AlarmConfig>()), Times.Never);
    }
}
