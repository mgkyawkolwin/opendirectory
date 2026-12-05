using Microsoft.JSInterop;
using MudBlazor;

namespace OpenDirectory.Presentation.Admin.Client.Services;

/// <summary>Holds the light/dark preference (persisted in the browser) and notifies the root component.</summary>
public sealed class ThemeService(IJSRuntime js)
{
    private const string Key = "obd.admin.theme";

    public bool IsDark { get; private set; }

    public event Action? Changed;

    public async Task InitializeAsync()
    {
        var stored = await js.InvokeAsync<string?>("localStorage.getItem", Key);
        IsDark = stored == "dark";
    }

    public async Task ToggleAsync()
    {
        IsDark = !IsDark;
        await js.InvokeVoidAsync("localStorage.setItem", Key, IsDark ? "dark" : "light");
        Changed?.Invoke();
    }

    public static readonly MudTheme Theme = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#1F4E8C",
            Secondary = "#0F766E",
            AppbarBackground = "#1F4E8C",
            Background = "#F4F6FA",
            Surface = "#FFFFFF",
            DrawerBackground = "#FFFFFF",
            DrawerText = "#1F2937",
            DrawerIcon = "#475569",
            TableLines = "#E5E9F0"
        },
        PaletteDark = new PaletteDark
        {
            Primary = "#6EA8FE",
            Secondary = "#2DD4BF",
            AppbarBackground = "#111827",
            Background = "#0B1220",
            Surface = "#141C2E",
            DrawerBackground = "#101827",
            DrawerText = "#E5E7EB",
            DrawerIcon = "#9CA3AF",
            TableLines = "#26314A"
        },
        LayoutProperties = new LayoutProperties { DefaultBorderRadius = "8px", DrawerWidthLeft = "256px" },
        Typography = new Typography
        {
            Default = new DefaultTypography
            {
                FontFamily = ["-apple-system", "BlinkMacSystemFont", "Segoe UI", "Roboto", "Helvetica Neue", "Arial", "sans-serif"]
            }
        }
    };
}
