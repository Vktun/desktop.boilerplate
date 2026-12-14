using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Vk.Dbp.DeviceModule.ViewModels;

namespace Vk.Dbp.DeviceModule.Views;

/// <summary>
/// 实时监控页。code-behind 仅承担 ScottPlot 桥接（纯视觉行为，LoginView 先例豁免）：
/// 订阅 VM 的 TrendDataChanged 事件重绘趋势图，VM 本身不依赖任何绘图库。
/// </summary>
public partial class DeviceMonitorView : UserControl
{
    private DeviceMonitorViewModel? _subscribedViewModel;
    private DispatcherOperation? _pendingTrendRefresh;

    /// <summary>
    /// 构造视图
    /// </summary>
    public DeviceMonitorView()
    {
        InitializeComponent();

        DataContextChanged += OnDataContextChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
        => Attach(DataContext as DeviceMonitorViewModel);

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsLoaded)
            Attach(e.NewValue as DeviceMonitorViewModel);
        else
            Detach();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => Detach();

    private void Attach(DeviceMonitorViewModel? viewModel)
    {
        if (ReferenceEquals(_subscribedViewModel, viewModel)) return;
        Detach();
        if (viewModel is null) return;
        _subscribedViewModel = viewModel;
        viewModel.TrendDataChanged += OnTrendDataChanged;
        viewModel.StartMonitoring();
        RenderTrend(viewModel);
    }

    private void Detach()
    {
        _pendingTrendRefresh?.Abort();
        _pendingTrendRefresh = null;
        if (_subscribedViewModel is null) return;
        _subscribedViewModel.TrendDataChanged -= OnTrendDataChanged;
        _subscribedViewModel.StopMonitoring();
        _subscribedViewModel = null;
    }

    private void OnTrendDataChanged(object? sender, EventArgs e)
    {
        // Query continuations may run off the UI thread; recheck the subscription
        // after dispatch because a cached page may have been unloaded in between.
        var source = sender as DeviceMonitorViewModel;
        if (source is null) return;
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(new Action(() => RefreshIfCurrent(source)));
            return;
        }
        RefreshIfCurrent(source);
    }

    private void RefreshIfCurrent(DeviceMonitorViewModel source)
    {
        if (!IsLoaded || !ReferenceEquals(_subscribedViewModel, source)) return;
        // Keep every VM sample, but coalesce bursts into one pending visual refresh.
        // Background priority yields to queued input and data binding work.
        if (_pendingTrendRefresh is not null) return;
        _pendingTrendRefresh = Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            _pendingTrendRefresh = null;
            if (IsLoaded && ReferenceEquals(_subscribedViewModel, source))
                RenderTrend(source);
        }));
    }

    private void RenderTrend(DeviceMonitorViewModel viewModel)
    {
        var plot = TrendPlot.Plot;
        plot.Clear();

        if (viewModel.CurrentTrend is { Count: > 1 } samples)
        {
            var xs = new double[samples.Count];
            var ys = new double[samples.Count];
            var hasValue = false;
            for (var i = 0; i < samples.Count; i++)
            {
                xs[i] = samples[i].Timestamp.ToOADate();
                ys[i] = samples[i].Value ?? double.NaN;
                if (samples[i].Value is not null)
                {
                    hasValue = true;
                }
            }

            if (hasValue)
            {
                plot.Add.Scatter(xs, ys);
                plot.Axes.DateTimeTicksBottom();
            }
        }

        TrendPlot.Refresh();
    }
}
