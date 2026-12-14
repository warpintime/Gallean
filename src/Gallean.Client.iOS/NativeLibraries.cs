using System.Reflection;
using System.Runtime.InteropServices;
using Foundation;

namespace Gallean.Client.iOS;

/// <summary>
/// Finds native libraries that the shared client imports by their plain name.
/// On iOS they are frameworks inside the app bundle, which the default lookup does not search.
/// </summary>
internal static class NativeLibraries
{
    public static void Register()
    {
        NativeLibrary.SetDllImportResolver(typeof(ClientApp).Assembly, Resolve);
    }

    private static nint Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        string path = Path.Combine(NSBundle.MainBundle.PrivateFrameworksPath!, $"{libraryName}.framework", libraryName);

        return NativeLibrary.TryLoad(path, out nint handle) ? handle : 0;
    }
}
