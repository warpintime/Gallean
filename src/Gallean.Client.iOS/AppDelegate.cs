using System.Globalization;
using Avalonia;
using Avalonia.iOS;
using Foundation;
using Gallean.Configuration;
using UIKit;

namespace Gallean.Client.iOS;

[Register("AppDelegate")]
public sealed class AppDelegate : AvaloniaAppDelegate<Avalonia.Application>
{
    private const long MaxGpuResourceSizeBytes = 512L * 1024 * 1024;

    /// <summary>
    /// How long the exit save may keep running after the app goes to the background.
    /// </summary>
    private static readonly TimeSpan SuspendGracePeriod = TimeSpan.FromSeconds(10);

    protected override AppBuilder CreateAppBuilder()
    {
        ConfigureCulture();
        ConfigurePlatform();

        return ClientApp
            .Configure(useDirectRendering: false)
            .UseiOS(this)
            .With(new iOSPlatformOptions
            {
                RenderingMode = [iOSRenderingMode.Metal, iOSRenderingMode.OpenGl]
            });
    }

    /// <summary>
    /// Sets the .NET culture from the first preferred language, falling back to the language alone or the invariant culture.
    /// </summary>
    private static void ConfigureCulture()
    {
        string? tag = NSLocale.PreferredLanguages.FirstOrDefault();
        CultureInfo culture = TryGetCulture(tag) ??
                              TryGetCulture(tag?.Split('-')[0]) ??
                              CultureInfo.InvariantCulture;

        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    private static CultureInfo? TryGetCulture(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        try
        {
            return CultureInfo.GetCultureInfo(name, predefinedOnly: true);
        }
        catch (CultureNotFoundException)
        {
            return null;
        }
    }

    private static void ConfigurePlatform()
    {
        NativeLibraries.Register();

        // The Documents folder is visible in the Files app, so the player can put the asset pack there and copy saves and logs.
        string root = NSFileManager.DefaultManager
            .GetUrls(NSSearchPathDirectory.DocumentDirectory, NSSearchPathDomain.User)[0]
            .Path!;

        AppDirectories.UseRoot(root);
        Directory.CreateDirectory(AppDirectories.Assets);
        ExcludeFromBackup(AppDirectories.Assets);

        // The game data ships as plain files in the app bundle, where RiseOfTheElves looks by default.
        ClientPlatform.AssetPackDirectory = AppDirectories.Assets;
        ClientPlatform.ImportsAssetPack = true;
        ClientPlatform.IsTouchFirst = true;
        ClientPlatform.FillsSafeArea = true;
        ClientPlatform.ChecksForUpdates = false;
        ClientPlatform.SuggestsNewAssetPack = false;
        ClientPlatform.MaxGpuResourceSizeBytes = MaxGpuResourceSizeBytes;
        ClientPlatform.CreateAudioDevice = static () => new IosAudioPlayer();
        ClientPlatform.Exit = ExitApplication;

        UIApplication.SharedApplication.IdleTimerDisabled = true;
        UIApplication.Notifications.ObserveDidEnterBackground(static (_, _) => OnEnteredBackground());
    }

    /// <summary>
    /// Keeps the asset pack, which is several gigabytes and replaceable, out of iCloud backups.
    /// </summary>
    private static void ExcludeFromBackup(string directory)
    {
        using NSUrl url = NSUrl.CreateFileUrl(directory, true, null);

        url.SetResource(NSUrl.IsExcludedFromBackupKey, NSNumber.FromBoolean(true));
    }

    private static void OnEnteredBackground()
    {
        UIApplication application = UIApplication.SharedApplication;
        nint task = UIApplication.BackgroundTaskInvalid;

        // Without a background task the system can suspend the process before the exit save reaches the disk.
        task = application.BeginBackgroundTask(EndTask);

        ClientPlatform.NotifySuspending();
        NSTimer.CreateScheduledTimer(SuspendGracePeriod, _ => EndTask());

        void EndTask()
        {
            if (task != UIApplication.BackgroundTaskInvalid)
            {
                application.EndBackgroundTask(task);
                task = UIApplication.BackgroundTaskInvalid;
            }
        }
    }

    /// <summary>
    /// Ends the game like closing the window does on desktop: the process goes away and the next launch starts fresh.
    /// </summary>
    private static void ExitApplication()
    {
        ClientPlatform.NotifyExiting();
        Environment.Exit(0);
    }
}
