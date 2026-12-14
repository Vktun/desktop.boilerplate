using System;
using Prism.Commands;
using Prism.Mvvm;
using Vk.Dbp.AccountModule.Models;
using Vk.Dbp.AccountModule.Services;

using Vk.Dbp.Contracts.Services;

namespace Vk.Dbp.AccountModule.ViewModels
{
    public class RoleEditDialogViewModel : BindableBase
    {
        private readonly IUiFeedbackService _feedback;
        private readonly IRoleService _roleService;
        private Role _role = new();
        private bool _isAddMode;
        private string _dialogTitle = string.Empty;
        private Action<bool>? _closeAction;

        public Role Role
        {
            get { return _role; }
            set { SetProperty(ref _role, value); }
        }

        public bool IsAddMode
        {
            get { return _isAddMode; }
            set { SetProperty(ref _isAddMode, value); }
        }

        public string DialogTitle
        {
            get { return _dialogTitle; }
            set { SetProperty(ref _dialogTitle, value); }
        }

        public DelegateCommand ConfirmCommand { get; }
        public DelegateCommand CancelCommand { get; }

        public RoleEditDialogViewModel(IRoleService roleService, IUiFeedbackService? feedback = null)
        {
            _feedback = feedback ?? LegacyUiFeedbackService.Instance;
            _roleService = roleService ?? throw new ArgumentNullException(nameof(roleService));
            
            ConfirmCommand = new DelegateCommand(async () =>
            {
                if (string.IsNullOrWhiteSpace(Role.Name))
                {
                    _feedback.Show("角色名称不能为空!", UiFeedbackKind.Warning);
                    return;
                }

                bool result;
                if (IsAddMode)
                {
                    result = await _roleService.CreateRoleAsync(Role);
                    if (result)
                    {
                        _feedback.Show("角色创建成功!", UiFeedbackKind.Success);
                        _closeAction?.Invoke(true);
                    }
                    else
                    {
                        _feedback.Show("角色创建失败!", UiFeedbackKind.Error);
                    }
                }
                else
                {
                    result = await _roleService.UpdateRoleAsync(Role);
                    if (result)
                    {
                        _feedback.Show("角色更新成功!", UiFeedbackKind.Success);
                        _closeAction?.Invoke(true);
                    }
                    else
                    {
                        _feedback.Show("角色更新失败!", UiFeedbackKind.Error);
                    }
                }
            });

            CancelCommand = new DelegateCommand(() =>
            {
                _closeAction?.Invoke(false);
            });
        }

        public void Initialize(Role? role, bool isAddMode, Action<bool> closeAction)
        {
            _closeAction = closeAction;
            IsAddMode = isAddMode;
            DialogTitle = isAddMode ? "新增角色" : "编辑角色";
            
            Role = isAddMode
                ? new Role
                {
                    IsEnabled = true,
                    CreatedTime = DateTime.Now
                }
                : role ?? throw new ArgumentNullException(nameof(role));
        }
    }
}
