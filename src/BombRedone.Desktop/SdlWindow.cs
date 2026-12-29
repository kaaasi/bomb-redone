using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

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

    /// <summary>Links all functions of this class now, so that none can be missing later.</summary>
    /// <exception cref="DllNotFoundException">SDL is not there under the name used here.</exception>
    /// <exception cref="EntryPointNotFoundException">SDL lacks a function.</exception>
    public static void Link()
    {
        foreach (var method in typeof(SdlWindow).GetMethods(BindingFlags.Static | BindingFlags.NonPublic))
        {
            if (method.IsDefined(typeof(DllImportAttribute), inherit: false))
                Marshal.Prelink(method);
        }
    }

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

    /// <summary>Neither maximized nor minimized.</summary>
    public static void Restore(nint window) => SDL_RestoreWindow(window);

    public static void Resize(nint window, int width, int height) => SDL_SetWindowSize(window, width, height);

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

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_RestoreWindow(nint window);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_SetWindowSize(nint window, int width, int height);
}

/// <summary>The window of MonoGame, with SDL for what MonoGame does not offer.</summary>
internal sealed class MonoGameWindow : IGameWindow
{
    private readonly GraphicsDeviceManager _graphics;
    private readonly GameWindow _window;

    /// <summary>
    /// Decision R9-D12 = A of the user (29.12.2026): full screen is a window without border over the whole display. With the
    /// default of MonoGame the display would switch to the resolution next to the size asked for.
    /// </summary>
    public MonoGameWindow(GraphicsDeviceManager graphics, GameWindow window)
    {
        _graphics = graphics;
        _window = window;
        graphics.HardwareModeSwitch = false;
    }

    public bool FullScreen => _graphics.IsFullScreen;

    public void Link() => SdlWindow.Link();

    public IReadOnlyList<DisplayArea> Displays() => SdlWindow.Displays();

    public int TitleBar() => SdlWindow.TitleBar(_window.Handle);

    public (DesktopArea Area, bool Maximized, bool Minimized) State() => SdlWindow.State(_window.Handle);

    public void Prepare(int width, int height)
    {
        Prefer(width, height);
        _graphics.ApplyChanges();
    }

    public void ToggleFullScreen(int width, int height)
    {
        Prefer(width, height);
        _graphics.ToggleFullScreen();
    }

    /// <summary>
    /// Back buffer, viewport and scissor rectangle, all three as MonoGame's SdlGameWindow.ClientResize sets them. (0, 0) if
    /// the first two differ.
    /// </summary>
    public (int Width, int Height) Picture
    {
        get
        {
            var device = _graphics.GraphicsDevice;
            var size = (device.PresentationParameters.BackBufferWidth, device.PresentationParameters.BackBufferHeight);
            return size == (device.Viewport.Width, device.Viewport.Height) ? size : (0, 0);
        }

        set
        {
            // The back buffer first: OpenGL counts the rows of the viewport from its lower edge.
            var device = _graphics.GraphicsDevice;
            device.PresentationParameters.BackBufferWidth = value.Width;
            device.PresentationParameters.BackBufferHeight = value.Height;
            device.Viewport = new Viewport(0, 0, value.Width, value.Height);
            device.ScissorRectangle = new Rectangle(0, 0, value.Width, value.Height);
        }
    }

    public void MoveTo(int x, int y) => _window.Position = new Point(x, y);

    public void Resize(int width, int height) => SdlWindow.Resize(_window.Handle, width, height);

    public void Restore() => SdlWindow.Restore(_window.Handle);

    public void Maximize() => SdlWindow.Maximize(_window.Handle);

    private void Prefer(int width, int height)
    {
        _graphics.PreferredBackBufferWidth = width;
        _graphics.PreferredBackBufferHeight = height;
    }
}
