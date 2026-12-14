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
        var runtime = new Runtime();
        using var model = new DeviceMonitorViewModel(new Realtime(), new Catalog(), runtime, bus);
        var original = view.DataContext;
        var start = new DateTime(2026, 1, 1);
        void Pump() => view.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
        void Publish(int index, string device = "SIM-SMOKE", DataQuality quality = DataQuality.Good)
        {
            bus.GetEvent<PointValuesChangedEvent>().Publish(new PointValuesBatchPayload
            {
                DeviceCode = device,
                Samples = new[] { new PointValueSnapshot
                {
                    PointId = 11, PointCode = "TEMP-SMOKE", DeviceCode = device,
                    Value = index, ValueText = index.ToString(), Quality = quality,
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
            // Observe actual scatter replacements between consecutive VM notifications.
            // All Prism UIThread callbacks in this burst are queued before the pump.
            int notifications = 0;
            int replacements = 0;
            Scatter? previous = chart.Plot.GetPlottables<Scatter>().SingleOrDefault();
            EventHandler observe = (_, _) =>
            {
                notifications++;
                var current = chart.Plot.GetPlottables<Scatter>().SingleOrDefault();
                if (!ReferenceEquals(previous, current)) replacements++;
                previous = current;
            };
            model.TrendDataChanged += observe;
            try
            {
                for (int i = 0; i < 605; i++) Publish(i);
                Pump();
            }
            finally
            {
                model.TrendDataChanged -= observe;
            }
            if (!ReferenceEquals(previous, chart.Plot.GetPlottables<Scatter>().SingleOrDefault()))
                replacements++;
            if (notifications != 605 || replacements != 1)
                throw new InvalidOperationException($"Monitor burst: expected 605 notifications and one scatter replacement, got {notifications}/{replacements}.");
            AssertTrend(600, 5, 604);
            var displayBefore = model.SelectedPoint!.DisplayValue;
            Publish(999, "OTHER-SIM");
            Pump();
            AssertTrend(600, 5, 604);
            if (model.SelectedPoint.DisplayValue != displayBefore)
                throw new InvalidOperationException("Foreign device updated the selected row.");
            Publish(999, quality: DataQuality.Uncertain);
            Pump();
            AssertTrend(600, 5, 604);

            void Status(DeviceRuntimeStatus previous, DeviceRuntimeStatus next)
            {
                runtime.Status = next;
                bus.GetEvent<DeviceStatusChangedEvent>().Publish(new DeviceStatusPayload
                {
                    DeviceId = 1, DeviceCode = "SIM-SMOKE", OldStatus = previous,
                    NewStatus = next, Message = "Offline smoke"
                });
                Pump();
            }
            Status(DeviceRuntimeStatus.Running, DeviceRuntimeStatus.Faulted);
            if (model.Devices.Single().StatusText != "故障" || !model.EngineStatusText.Contains("故障 1"))
                throw new InvalidOperationException("Monitor fault status not propagated.");
            Status(DeviceRuntimeStatus.Faulted, DeviceRuntimeStatus.Running);
            if (model.Devices.Single().StatusText != "运行中" || model.EngineStatusText.Contains("故障"))
                throw new InvalidOperationException("Monitor recovery status not propagated.");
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

                // Run the queued Prism callback, but stop before Background rendering.
                var beforeDetach = chart.Plot.GetPlottables<Scatter>().Single();
                Publish(608);
                view.Dispatcher.Invoke(DispatcherPriority.DataBind, new Action(() => { }));
                if (model.CurrentTrend?[599].Value != 608 ||
                    !ReferenceEquals(beforeDetach, chart.Plot.GetPlottables<Scatter>().Single()))
                    throw new InvalidOperationException("Expected an accepted sample with a pending render.");
                view.DataContext = null;
                Pump();
                if (!ReferenceEquals(beforeDetach, chart.Plot.GetPlottables<Scatter>().Single()))
                    throw new InvalidOperationException("Detached monitor executed a queued render.");
                view.DataContext = model;
                Pump();
                AssertTrend(600, 9, 608);

                // Publish from a worker, then drain the actual UIThread subscription.
                Task.Run(() => Publish(609)).GetAwaiter().GetResult();
                Pump();
                AssertTrend(600, 10, 609);

                // Queue a worker event against the old subscription and replace
                // the context before the dispatcher can deliver that callback.
                Task.Run(() => Publish(9999)).GetAwaiter().GetResult();
                view.DataContext = null;
                view.DataContext = model;
                Pump();
                AssertTrend(600, 10, 609);
                Task.Run(() => Publish(610)).GetAwaiter().GetResult();
                Pump();
                AssertTrend(600, 11, 610);

                // Deterministic multi-batch stress: allow dispatcher input and
                // rendering to drain between worker bursts; verify every window.
                int nextIndex = 611;
                for (int batch = 0; batch < 20; batch++)
                {
                    int firstIndex = nextIndex;
                    int lastIndex = firstIndex + 249;
                    Task.Run(() =>
                    {
                        for (int i = firstIndex; i <= lastIndex; i++) Publish(i);
                    }).GetAwaiter().GetResult();
                    bool inputProcessed = false;
                    view.Dispatcher.BeginInvoke(DispatcherPriority.Input,
                        new Action(() => inputProcessed = true));
                    Pump();
                    if (!inputProcessed)
                        throw new InvalidOperationException("Monitor input work did not drain.");
                    AssertTrend(600, lastIndex - 599, lastIndex);
                    nextIndex = lastIndex + 1;
                }

                // Cycle the same visual 100 times. A detached event must not
                // change the buffer, and each reattached event must append once.
                int cycleNotifications = 0;
                EventHandler countCycle = (_, _) => cycleNotifications++;
                model.TrendDataChanged += countCycle;
                try
                {
                    for (int cycle = 0; cycle < 100; cycle++)
                    {
                        host.Content = null;
                        Pump();
                        if (view.IsLoaded)
                            throw new InvalidOperationException("Monitor cycle failed to unload.");
                        Publish(99999);
                        Pump();
                        if (model.CurrentTrend?[599].Value != nextIndex - 1)
                            throw new InvalidOperationException("Detached cycle accepted data.");
                        host.Content = view;
                        host.UpdateLayout();
                        Pump();
                        if (!view.IsLoaded)
                            throw new InvalidOperationException("Monitor cycle failed to reload.");
                        Publish(nextIndex);
                        Pump();
                        AssertTrend(600, nextIndex - 599, nextIndex);
                        nextIndex++;
                    }
                }
                finally
                {
                    model.TrendDataChanged -= countCycle;
                }
                if (cycleNotifications != 100)
                    throw new InvalidOperationException($"Expected 100 cycle notifications, got {cycleNotifications}.");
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
        internal DeviceRuntimeStatus Status { get; set; } = DeviceRuntimeStatus.Running;
        public DeviceRuntimeStatus GetDeviceStatus(int deviceId) => Status;
        public IReadOnlyDictionary<int, DeviceRuntimeStatus> GetAllDeviceStatuses() =>
            new Dictionary<int, DeviceRuntimeStatus> { [1] = Status };
    }
}
#endif
