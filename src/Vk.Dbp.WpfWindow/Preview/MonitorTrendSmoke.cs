#if ANTD_PREVIEW
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;
using Prism.Events;
using ScottPlot.Plottables;
using ScottPlot.WPF;
using Vk.Dbp.Contracts.Industrial;
using Vk.Dbp.DeviceModule.Models;
using Vk.Dbp.DeviceModule.Services;
using Vk.Dbp.DeviceModule.ViewModels;
using Vk.Dbp.DeviceModule.Views;

namespace Dabp.WpfWindow.Preview;

internal static class MonitorTrendSmoke
{
    internal static void Verify(DeviceMonitorView view)
    {
        var chart = (WpfPlot)view.FindName("TrendPlot");
        var bus = new EventAggregator();
        using var model = new DeviceMonitorViewModel(new Realtime(), new Catalog(), new Runtime(), bus);
        var original = view.DataContext;
        var start = new DateTime(2026, 1, 1);
        void Pump() => view.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
        void Publish(int index)
        {
            bus.GetEvent<PointValuesChangedEvent>().Publish(new PointValuesBatchPayload
            {
                DeviceCode = "SIM-SMOKE",
                Samples = new[] { new PointValueSnapshot
                {
                    PointId = 11, PointCode = "TEMP-SMOKE", DeviceCode = "SIM-SMOKE",
                    Value = index, ValueText = index.ToString(), Quality = DataQuality.Good,
                    Timestamp = start.AddSeconds(index)
                } }
            });
        }
        void AssertTrend(int count, int first, int last)
        {
            var samples = model.CurrentTrend ?? throw new InvalidOperationException("Monitor trend missing.");
            var points = chart.Plot.GetPlottables<Scatter>().Single().Data.GetScatterPoints();
            if (samples.Count != count || points.Count != count)
                throw new InvalidOperationException("Monitor trend count mismatch.");
            for (int i = 0; i < count; i++)
            {
                if (points[i].Y != first + i || Math.Abs(points[i].X - start.AddSeconds(first + i).ToOADate()) > 1e-9)
                    throw new InvalidOperationException("Monitor chart sample mismatch.");
            }
            if (points[count - 1].Y != last)
                throw new InvalidOperationException("Monitor last sample mismatch.");
        }

        try
        {
            view.DataContext = model;
            model.RefreshCommand.Execute();
            Pump();
            if (model.SelectedPoint?.Code != "TEMP-SMOKE")
                throw new InvalidOperationException("Monitor initial selection missing.");
            // Publish through the actual Prism UIThread subscription.
            for (int i = 0; i < 605; i++) Publish(i);
            Pump();
            AssertTrend(600, 5, 604);
            model.TogglePauseCommand.Execute();
            Publish(605);
            Pump();
            AssertTrend(600, 5, 604);
            model.TogglePauseCommand.Execute();
            Publish(605);
            Pump();
            AssertTrend(600, 6, 605);

            view.DataContext = null;
            Pump();
            Publish(606);
            Pump();
            AssertTrend(600, 6, 605);
            view.DataContext = model;
            Pump();
            Publish(606);
            Pump();
            AssertTrend(600, 7, 606);

            // Remove the actual visual from its host without replacing DataContext.
            var host = System.Windows.Window.GetWindow(view)
                ?? throw new InvalidOperationException("Monitor host missing.");
            if (!ReferenceEquals(host.Content, view))
                throw new InvalidOperationException("Unexpected monitor host content.");
            try
            {
                host.Content = null;
                Pump();
                if (view.IsLoaded)
                    throw new InvalidOperationException("Monitor did not unload.");
                Publish(607);
                Pump();
                var detached = model.CurrentTrend;
                if (detached is null || detached.Count != 600 || detached[599].Value != 606)
                    throw new InvalidOperationException("Unloaded monitor accepted an event.");

                host.Content = view;
                host.UpdateLayout();
                Pump();
                if (!view.IsLoaded || !ReferenceEquals(view.DataContext, model))
                    throw new InvalidOperationException("Monitor did not reload with its original context.");
                AssertTrend(600, 7, 606);
                Publish(607);
                Pump();
                AssertTrend(600, 8, 607);
            }
            finally
            {
                if (!ReferenceEquals(host.Content, view))
                {
                    host.Content = view;
                    host.UpdateLayout();
                    Pump();
                }
            }
        }
        finally
        {
            view.DataContext = original;
            chart.Plot.Clear();
            chart.Refresh();
            Pump();
        }
    }

    private sealed class Realtime : IRealtimeDataService
    {
        public PointValueSnapshot? GetSnapshot(string pointCode) => null;
        public IReadOnlyList<PointValueSnapshot> GetDeviceSnapshots(int deviceId) => Array.Empty<PointValueSnapshot>();
        public IReadOnlyList<PointValueSnapshot> GetAllSnapshots() => Array.Empty<PointValueSnapshot>();
        public IReadOnlyList<PointValueSnapshot> GetTrendWindow(string pointCode, int maxCount) => Array.Empty<PointValueSnapshot>();
    }

    private sealed class Catalog : IDeviceCatalogService
    {
        public Task<List<DeviceSummary>> GetDevicesAsync(bool includeDisabled = false) => Task.FromResult(new List<DeviceSummary>
        {
            new() { Id = 1, Code = "SIM-SMOKE", Name = "Offline", ProtocolType = "Simulated", IsEnabled = true }
        });
        public Task<List<PointDefinition>> GetPointsAsync(int deviceId) => Task.FromResult(new List<PointDefinition>
        {
            new() { Id = 11, DeviceId = 1, Code = "TEMP-SMOKE", Name = "Temperature", Address = "const(0)", IsEnabled = true }
        });
        public Task<List<CommandDefinition>> GetCommandsAsync(int deviceId) => throw new NotSupportedException();
    }

    private sealed class Runtime : IDeviceRuntimeService
    {
        public Task StartAsync() => throw new NotSupportedException();
        public Task StopAsync() => throw new NotSupportedException();
        public Task RestartDeviceAsync(int deviceId) => throw new NotSupportedException();
        public Task<CommandResult> ExecuteCommandAsync(int commandId) => throw new NotSupportedException();
        public DeviceRuntimeStatus GetDeviceStatus(int deviceId) => DeviceRuntimeStatus.Running;
        public IReadOnlyDictionary<int, DeviceRuntimeStatus> GetAllDeviceStatuses() =>
            new Dictionary<int, DeviceRuntimeStatus> { [1] = DeviceRuntimeStatus.Running };
    }
}
#endif
