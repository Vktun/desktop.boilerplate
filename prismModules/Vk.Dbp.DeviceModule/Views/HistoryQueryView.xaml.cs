using System.Windows;
using System.Windows.Controls;
using Vk.Dbp.DeviceModule.ViewModels;

namespace Vk.Dbp.DeviceModule.Views;

/// <summary>
/// 趋势历史查询页。code-behind 仅承担 ScottPlot 桥接（DeviceMonitorView 同款模式）。
/// </summary>
public partial class HistoryQueryView : UserControl
{
    private HistoryQueryViewModel? _subscribedViewModel;

    /// <summary>
    /// 构造视图
    /// </summary>
    public HistoryQueryView()
    {
        InitializeComponent();

        DataContextChanged += OnDataContextChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
        => Attach(DataContext as HistoryQueryViewModel);

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsLoaded)
            Attach(e.NewValue as HistoryQueryViewModel);
        else
            Detach();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => Detach();

    private void Attach(HistoryQueryViewModel? viewModel)
    {
        if (ReferenceEquals(_subscribedViewModel, viewModel)) return;
        Detach();
        if (viewModel is null) return;
        _subscribedViewModel = viewModel;
        viewModel.SamplesChanged += OnSamplesChanged;
        RenderTrend(viewModel);
    }

    private void Detach()
    {
        if (_subscribedViewModel is null) return;
        _subscribedViewModel.SamplesChanged -= OnSamplesChanged;
        _subscribedViewModel = null;
    }

    private void OnSamplesChanged(object? sender, EventArgs e)
    {
        // Query continuations may run off the UI thread; recheck the subscription
        // after dispatch because a cached page may have been unloaded in between.
        var source = sender as HistoryQueryViewModel;
        if (source is null) return;
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(new Action(() => RefreshIfCurrent(source)));
            return;
        }
        RefreshIfCurrent(source);
    }

    private void RefreshIfCurrent(HistoryQueryViewModel source)
    {
        if (IsLoaded && ReferenceEquals(_subscribedViewModel, source))
            RenderTrend(source);
    }

    private void RenderTrend(HistoryQueryViewModel viewModel)
    {
        var plot = TrendPlot.Plot;
        plot.Clear();

        if (viewModel.CurrentSamples is { Count: > 1 } samples)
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
