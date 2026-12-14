using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using SkiaSharp;

namespace Gallean.Client.Tests;

[NonParallelizable]
public sealed class DeferredImageDisposerTests
{
    [AvaloniaTest]
    public void KeepImageUntilFrameRenderedTest()
    {
        Window window = new();
        DeferredImageDisposer disposer = new();
        SKImage first = CreateImage();
        SKImage second = CreateImage();

        disposer.SetView(window);
        window.Show();
        disposer.Dispose(first);
        disposer.Dispose(second);

        Assert.That(first.Handle, Is.Not.EqualTo(IntPtr.Zero));
        Assert.That(second.Handle, Is.Not.EqualTo(IntPtr.Zero));

        RenderFrames();

        Assert.That(first.Handle, Is.EqualTo(IntPtr.Zero));
        Assert.That(second.Handle, Is.EqualTo(IntPtr.Zero));

        window.Close();
    }

    [AvaloniaTest]
    public void DisposeImageAddedLaterTest()
    {
        Window window = new();
        DeferredImageDisposer disposer = new();
        SKImage first = CreateImage();
        SKImage second = CreateImage();

        window.Show();
        disposer.SetView(window);
        disposer.Dispose(first);
        RenderFrames();

        disposer.Dispose(second);

        Assert.That(second.Handle, Is.Not.EqualTo(IntPtr.Zero));

        RenderFrames();

        Assert.That(second.Handle, Is.EqualTo(IntPtr.Zero));

        window.Close();
    }

    [AvaloniaTest]
    public void DisposeImageBeforeViewShownTest()
    {
        DeferredImageDisposer disposer = new();
        SKImage image = CreateImage();

        disposer.SetView(new Border());
        disposer.Dispose(image);

        Assert.That(image.Handle, Is.EqualTo(IntPtr.Zero));
    }

    private static void RenderFrames()
    {
        for (int frame = 0; frame < 3; frame++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }

        Dispatcher.UIThread.RunJobs();
    }

    private static SKImage CreateImage()
    {
        using SKBitmap bitmap = new(4, 4);

        return SKImage.FromBitmap(bitmap);
    }
}
