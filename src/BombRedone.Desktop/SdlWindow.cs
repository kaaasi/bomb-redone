using System.Reflection;
using System.Runtime.InteropServices;

namespace BombRedone.Desktop;

/// <summary>
/// What MonoGame does not tell about its window and the displays, asked from the SDL library MonoGame has loaded
/// (MonoGame.Framework.DesktopGL: <c>GameWindow.Handle</c> is the SDL window). All areas are in SDL's units.
/// </summary>
internal static class SdlWindow
{
    private const string Library = "SDL2";
    private const uint Minimized = 0x40, MaximizedFlag = 0x80;

    static SdlWindow() => NativeLibrary.SetDllImportResolver(typeof(SdlWindow).Assembly, Resolve);

    /// <summary>The displays; none if SDL cannot tell.</summary>
    public static IReadOnlyList<DisplayArea> Displays()
    {
        var displays = new List<DisplayArea>();
        for (var i = 0; i < SDL_GetNumVideoDisplays(); i++)
        {
            if (SDL_GetDisplayBounds(i, out var bounds) != 0)
                continue;
            displays.Add(new DisplayArea(bounds, SDL_GetDisplayUsableBounds(i, out var usable) == 0 ? usable : bounds));
        }

        return displays;
    }

    /// <summary>Height of the title bar; 0 if the window system does not tell.</summary>
    public static int TitleBar(nint window) =>
        SDL_GetWindowBordersSize(window, out var top, out _, out _, out _) == 0 ? Math.Max(top, 0) : 0;

    /// <summary>The client area and the state at the same moment (MonoGame's ClientBounds follows with the next event).</summary>
    public static (DesktopArea Area, bool Maximized, bool Minimized) State(nint window)
    {
        SDL_GetWindowPosition(window, out var x, out var y);
        SDL_GetWindowSize(window, out var width, out var height);
        var flags = SDL_GetWindowFlags(window);
        return (new DesktopArea(x, y, width, height), (flags & MaximizedFlag) != 0, (flags & Minimized) != 0);
    }

    public static void Maximize(nint window) => SDL_MaximizeWindow(window);

    private static nint Resolve(string name, Assembly assembly, DllImportSearchPath? path)
    {
        if (name != Library || OperatingSystem.IsWindows())
            return 0;
        // The file names in the runtimes folders of MonoGame.
        return NativeLibrary.TryLoad(OperatingSystem.IsMacOS() ? "libSDL2-2.0.0.dylib" : "libSDL2-2.0.so.0", assembly, path,
            out var library)
            ? library
            : 0;
    }

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_GetNumVideoDisplays();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_GetDisplayBounds(int display, out DesktopArea area);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_GetDisplayUsableBounds(int display, out DesktopArea area);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_GetWindowBordersSize(nint window, out int top, out int left, out int bottom, out int right);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_GetWindowPosition(nint window, out int x, out int y);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_GetWindowSize(nint window, out int width, out int height);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern uint SDL_GetWindowFlags(nint window);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_MaximizeWindow(nint window);
}
