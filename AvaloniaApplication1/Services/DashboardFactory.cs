using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AvaloniaApplication1.Models;
using AvaloniaApplication1.ViewModels;
using AvaloniaApplication1.ViewModels.Widgets;

namespace AvaloniaApplication1.Services;

public static class DashboardFactory
{
    // Єдине місце, де складається TagId: "{deviceId}/{sensorId}"
    public static string TagId(string deviceId, string sensor) => $"{deviceId}/{sensor}";

    public static List<DashboardViewModel> Create(AppConfig config) =>
        config.Dashboards.Select(d => CreateDashboard(config, d)).ToList();

    public static DashboardViewModel CreateDashboard(AppConfig config, DashboardConfig dash)
    {
        var widgets = new List<WidgetViewModelBase>();
        foreach (var w in dash.Widgets)
        {
            var widget = CreateWidget(config, w);
            if (widget != null) widgets.Add(widget);
        }

        return new DashboardViewModel(config, dash, widgets);
    }

    public static WidgetViewModelBase? CreateWidget(AppConfig config, WidgetConfig w)
    {
        if (w.Type.Equals("note", StringComparison.OrdinalIgnoreCase))
        {
            return new NoteWidgetViewModel(w.Text ?? "", w.FontSize ?? 16)
            {
                Title = "Нотатка", X = w.X, Y = w.Y, Width = w.Width, Height = w.Height, Config = w
            };
        }
        // Кожен віджет сам вказує, з якого пристрою його датчик
        var device = config.Devices.FirstOrDefault(d => d.Id == w.DeviceId);
        if (device == null)
        {
            Debug.WriteLine($"[Config] Віджет '{w.Title}': невідомий пристрій '{w.DeviceId}', пропущено");
            return null;
        }

        if (device.Sensors.All(s => s.Tag != w.Sensor))
        {
            Debug.WriteLine($"[Config] Віджет '{w.Title}': у пристрої '{device.Id}' немає датчика '{w.Sensor}', пропущено");
            return null;
        }

        var tagId = TagId(device.Id, w.Sensor);
        var title = string.IsNullOrWhiteSpace(w.Title) ? w.Sensor : w.Title;

        switch (w.Type.ToLowerInvariant())
        {
            case "gauge":
                return new GaugeWidgetViewModel(tagId, title, w.Unit, w.Min ?? 0, w.Max ?? 100, w.LowWarning, w.HighCritical)
                {
                    X = w.X, Y = w.Y, Width = w.Width, Height = w.Height, Config = w
                };

            case "chart":
                return new ChartWidgetViewModel(tagId, title, w.Unit, w.MaxPoints ?? 50)
                {
                    X = w.X, Y = w.Y, Width = w.Width, Height = w.Height, Config = w
                };
            case "indicator":
                return new IndicatorWidgetViewModel(tagId, title, w.OnText, w.OffText)
                {
                    X = w.X, Y = w.Y, Width = w.Width, Height = w.Height, Config = w
                };
            case "input":
            {
                var inputSensor = device.Sensors.First(s => s.Tag == w.Sensor);
                var input = new InputWidgetViewModel(device.Id, inputSensor, title, w, () => ConfigManager.Save(config))
                {
                    X = w.X, Y = w.Y, Width = w.Width, Height = w.Height, Config = w
                };
                input.EnforceMinSize();
                return input;
            }
            default:
                Debug.WriteLine($"[Config] Невідомий тип віджета '{w.Type}', пропущено");
                return null;
        }
    }
}