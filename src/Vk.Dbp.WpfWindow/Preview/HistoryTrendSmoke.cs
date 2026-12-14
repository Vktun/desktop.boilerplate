#if ANTD_PREVIEW
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;
using ScottPlot.Plottables;
using ScottPlot.WPF;
using Vk.Dbp.Contracts.Services;
using Vk.Dbp.DeviceModule.Models;
using Vk.Dbp.DeviceModule.Services;
using Vk.Dbp.DeviceModule.ViewModels;
using Vk.Dbp.DeviceModule.Views;

namespace Dabp.WpfWindow.Preview;

/// <summary>
/// Exercise the real history query command and chart subscription with strictly
/// in-memory service responses. No database, exporter, or device is started.
/// </summary>
internal static class HistoryTrendSmoke
{
    internal static void Verify(HistoryQueryView view, string profile, string evidenceDirectory)
    {
        var plot = (view.FindName("TrendPlot") as WpfPlot
            ?? throw new InvalidOperationException("History TrendPlot missing.")).Plot;
        var start = new DateTime(2026, 1, 1, 8, 0, 0);
        var end = start.AddHours(1);
        var history = new MemoryHistory(start, end);
        var catalog = new MemoryCatalog();
        var model = new HistoryQueryViewModel(history, catalog, new DisabledExport(), new StrictFeedback())
        {
            SelectedRangePreset = "自定义",
            CustomStart = start,
            CustomEnd = end,
        };
        var originalContext = view.DataContext;

        void Pump() => view.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));

        void Query(IReadOnlyList<HistoryPoint> response)
        {
            history.Response = response.ToList();
            int before = history.QueryCount;
            if (!model.QueryCommand.CanExecute())
                throw new InvalidOperationException("History query command is unexpectedly disabled.");
            model.QueryCommand.Execute();
            // Completed in-memory tasks return synchronously; pump template/binding
            // work without blocking the dispatcher or invoking a production service.
            Pump();
            if (history.QueryCount != before + 1 || model.IsQuerying ||
                model.CurrentSamples is null || !model.CurrentSamples.SequenceEqual(response))
                throw new InvalidOperationException("History query did not publish the expected response.");
        }

        void AssertSeries(IReadOnlyList<HistoryPoint> expected)
        {
            var series = plot.GetPlottables<Scatter>().ToArray();
            if (series.Length != 1)
                throw new InvalidOperationException("Expected exactly one history trend series.");
            var points = series[0].Data.GetScatterPoints();
            if (points.Count != expected.Count)
                throw new InvalidOperationException("History chart point count mismatch.");
            for (int i = 0; i < points.Count; i++)
            {
                double x = expected[i].Timestamp.ToOADate();
                double y = expected[i].Value ?? double.NaN;
                if (Math.Abs(points[i].X - x) > 1e-9 ||
                    (double.IsNaN(y) ? !double.IsNaN(points[i].Y) : points[i].Y != y))
                    throw new InvalidOperationException("History chart data mismatch at " + i);
            }
        }

        void AssertEmpty()
        {
            if (plot.GetPlottables().Any())
                throw new InvalidOperationException("Old trend remained after empty/non-numeric history.");
        }

        var samples = Enumerable.Range(0, 2000).Select(i => new HistoryPoint
        {
            Timestamp = start.AddSeconds(i),
            Value = i % 97 == 0 ? null : 42 + 6 * Math.Sin(i / 60d)
        }).ToArray();

        try
        {
            view.DataContext = model;
            // Use the same selection property setters as the bound Select controls.
            model.Devices.Add(catalog.Device);
            model.SelectedDevice = catalog.Device;
            Pump();
            if (model.SelectedPoint?.Code != "TEMP-SMOKE")
                throw new InvalidOperationException("Enabled history point was not selected.");

            Query(samples);
            if (!model.HasResult || !model.ExportCommand.CanExecute())
                throw new InvalidOperationException("History result state did not enable export.");
            AssertSeries(samples);
            plot.SavePng(Path.Combine(evidenceDirectory, profile + "-HistoryQueryView-bound.png"), 640, 360);

            Query(Array.Empty<HistoryPoint>());
            if (model.HasResult || model.ExportCommand.CanExecute())
                throw new InvalidOperationException("Empty result did not reset query/export state.");
            AssertEmpty();

            var missing = samples.Take(2).Select(p => p with { Value = null }).ToArray();
            Query(missing);
            if (!model.HasResult || model.CountText != "--")
                throw new InvalidOperationException("Non-numeric history statistics are incorrect.");
            AssertEmpty();

            Query(samples);
            AssertSeries(samples);
            var replacement = samples.Select(p => p with { Value = p.Value + 10 }).ToArray();

            // Switching DataContext must detach the old VM subscription. A
            // query on that old VM must not change the loaded view's plot.
            view.DataContext = null;
            Pump();
            Query(replacement);
            AssertSeries(samples);
            view.DataContext = model;
            Pump();
            AssertSeries(replacement);
        }
        finally
        {
            view.DataContext = originalContext;
            plot.Clear();
            (view.FindName("TrendPlot") as WpfPlot)?.Refresh();
            Pump();
        }
    }

    private sealed class MemoryCatalog : IDeviceCatalogService
    {
        internal DeviceSummary Device { get; } = new()
        {
            Id = 1, Code = "SIM-SMOKE", Name = "Offline simulator",
            ProtocolType = "Simulated", IsEnabled = true
        };
        public Task<List<DeviceSummary>> GetDevicesAsync(bool includeDisabled = false) =>
            Task.FromResult(new List<DeviceSummary> { Device });
        public Task<List<PointDefinition>> GetPointsAsync(int deviceId)
        {
            if (deviceId != Device.Id) throw new InvalidOperationException("Unexpected device.");
            return Task.FromResult(new List<PointDefinition>
            {
                new() { Id = 11, DeviceId = 1, Code = "TEMP-SMOKE", Name = "Temperature",
                        Address = "const(42)", IsEnabled = true },
                new() { Id = 12, DeviceId = 1, Code = "DISABLED-SMOKE", Name = "Disabled",
                        Address = "const(0)", IsEnabled = false }
            });
        }
        public Task<List<CommandDefinition>> GetCommandsAsync(int deviceId) =>
            throw new InvalidOperationException("Device commands forbidden in offline history smoke.");
    }

    private sealed class MemoryHistory(DateTime expectedStart, DateTime expectedEnd) : IHistoryDataService
    {
        internal List<HistoryPoint> Response { get; set; } = [];
        internal int QueryCount { get; private set; }
        public Task<List<HistoryPoint>> QueryAsync(string pointCode, DateTime startTime, DateTime endTime, int maxPoints)
        {
            if (pointCode != "TEMP-SMOKE" || startTime != expectedStart || endTime != expectedEnd ||
                maxPoints != HistoryQueryViewModel.MaxChartPoints || Response.Count > maxPoints)
                throw new InvalidOperationException("Unexpected history query arguments.");
            QueryCount++;
            return Task.FromResult(Response.ToList());
        }
        public void Enqueue(IReadOnlyList<PointValueSnapshot> samples) => throw new NotSupportedException();
        public Task<int> FlushAsync() => throw new NotSupportedException();
        public Task<int> FlushIfDueAsync() => throw new NotSupportedException();
        public Task<PointAggregate?> GetAggregateAsync(string pointCode, DateTime startTime, DateTime endTime) =>
            throw new NotSupportedException();
        public Task<int> PurgeExpiredAsync(int retentionDays) => throw new NotSupportedException();
    }

    private sealed class StrictFeedback : IUiFeedbackService
    {
        public void Show(string message, UiFeedbackKind kind = UiFeedbackKind.Info) =>
            throw new InvalidOperationException("Unexpected history feedback: " + message);
    }

    private sealed class DisabledExport : IExportService
    {
        public Task<string> ExportToCsvAsync<T>(IEnumerable<T> data, string fileName) where T : class =>
            throw new NotSupportedException();
        public Task<string> ExportToExcelAsync<T>(IEnumerable<T> data, string fileName) where T : class =>
            throw new NotSupportedException();
        public Task<string> ExportToExcelAsync<T>(IEnumerable<T> data, string fileName, ExcelExportOptions? options) where T : class =>
            throw new NotSupportedException();
        public Task<string> ExportToPdfAsync<T>(IEnumerable<T> data, string fileName, string? title = null) where T : class =>
            throw new NotSupportedException();
        public Task<IEnumerable<T>> ImportFromCsvAsync<T>(string filePath) where T : class, new() =>
            throw new NotSupportedException();
        public string? ShowSaveFileDialog(string defaultFileName, string filter) => throw new NotSupportedException();
        public string? ShowOpenFileDialog(string filter) => throw new NotSupportedException();
        public Task<bool> OpenExportedFileAsync(string filePath) => throw new NotSupportedException();
    }
}
#endif
