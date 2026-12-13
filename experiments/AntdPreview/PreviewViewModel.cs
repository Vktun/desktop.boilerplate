using System.Collections.ObjectModel;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Prism.Commands;
using Prism.Mvvm;
using Vk.Dbp.AdminWindow.ViewModels;

namespace Vk.Dbp.AntdPreview;

public sealed class PreviewViewModel : BindableBase
{
    public AdminShellViewModel Shell { get; } = new();
    private readonly DeviceRow[] _all = Enumerable.Range(1, 128)
        .Select(i => new DeviceRow($"D-{i:D4}", $"设备 {i:D4}", i % 9 == 0 ? "告警" : i % 7 == 0 ? "离线" : "运行中"))
        .ToArray();

    public ObservableCollection<DeviceRow> Rows { get; } = [];
    public string[] StatusOptions { get; } = ["运行中", "告警", "离线"];
    public IReadOnlyList<OrganizationNode> Organizations { get; } =
    [
        new("管理中心", [new("第一供热区域", [new("1号换热站", []), new("2号换热站", [])]),
                         new("第二供热区域", [new("3号换热站", [])])]),
    ];
    public DeviceSettings Settings { get; } = new();

    public DelegateCommand SearchCommand { get; }
    public DelegateCommand ResetCommand { get; }
    public DelegateCommand RefreshCommand { get; }
    private string _keyword = string.Empty;
    private object? _status;
    private string _appliedKeyword = string.Empty;
    private string? _appliedStatus;
    private object? _organization;
    private int _page = 1;
    private int _pageSize = 10;
    private int _total;
    private bool _refreshing;

    public PreviewViewModel()
    {
        SearchCommand = new DelegateCommand(Search);
        ResetCommand = new DelegateCommand(() => { Keyword = string.Empty; Status = null; Search(); });
        RefreshCommand = new DelegateCommand(Reload);
        Reload();
    }
    public string Keyword { get => _keyword; set => SetProperty(ref _keyword, value ?? string.Empty); }
    public object? Status { get => _status; set => SetProperty(ref _status, value); }
    public object? Organization { get => _organization; set => SetProperty(ref _organization, value); }
    public int Page { get => _page; set { if (SetProperty(ref _page, Math.Max(1, value))) Reload(); } }
    public int PageSize { get => _pageSize; set { if (SetProperty(ref _pageSize, Math.Max(1, value))) { _page = 1; Reload(); } } }
    public int Total { get => _total; private set => SetProperty(ref _total, value); }

    private void Search()
    {
        _appliedKeyword = Keyword.Trim();
        _appliedStatus = Status as string;
        _page = 1;
        Reload();
    }

    private void Reload()
    {
        if (_refreshing) return;
        _refreshing = true;
        try
        {
            var items = _all.Where(x =>
                (x.Name.Contains(_appliedKeyword, StringComparison.OrdinalIgnoreCase) ||
                 x.Code.Contains(_appliedKeyword, StringComparison.OrdinalIgnoreCase)) &&
                (_appliedStatus is null || x.Status == _appliedStatus)).ToArray();
            Total = items.Length;
            _page = Math.Clamp(_page, 1, Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize)));
            Rows.Clear();
            foreach (var item in items.Skip((_page - 1) * PageSize).Take(PageSize)) Rows.Add(item);
            RaisePropertyChanged(nameof(Page));
        }
        finally { _refreshing = false; }
    }

    public sealed record DeviceRow(string Code, string Name, string Status);
    public sealed record OrganizationNode(string Name, IReadOnlyList<OrganizationNode> Children);
    public sealed class DeviceSettings
    {
        [Category("基本信息"), DisplayName("设备编号"), ReadOnly(true)]
        public string Code { get; } = "D-0001";
        [Category("通讯"), DisplayName("采集周期 (ms)"), Range(100, 60000)]
        public int PollInterval { get; set; } = 1000;
        [Category("通讯"), DisplayName("启用通讯")]
        public bool Enabled { get; set; } = true;
        [Category("参数"), DisplayName("目标频率 (Hz)"), Range(0, 50)]
        public decimal Frequency { get; set; } = 45.5m;
    }
}
