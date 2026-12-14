using Avalonia;
using Avalonia.Rendering.Composition;
using Avalonia.Threading;
using SkiaSharp;

namespace Gallean.Client;

/// <summary>
/// Disposes images once the render thread can no longer draw them.
/// The scene on the render thread keeps using the images of a removed control until the next frame without it is rendered.
/// </summary>
internal sealed class DeferredImageDisposer
{
    private readonly Lock locker = new();
    private List<SKImage> pending = [];
    private bool scheduled;
    private volatile Compositor? compositor;

    /// <summary>
    /// Sets the view that draws the images. Until it is shown, images are disposed at once.
    /// </summary>
    public void SetView(Visual view)
    {
        view.AttachedToVisualTree += (_, _) => UpdateCompositor(view);
        UpdateCompositor(view);
    }

    public void Dispose(SKImage image)
    {
        Compositor? current = compositor;

        if (current is null)
        {
            image.Dispose();

            return;
        }

        lock (locker)
        {
            pending.Add(image);

            if (scheduled)
            {
                return;
            }

            scheduled = true;
        }

        Dispatcher.UIThread.Post(() => DisposePendingAsync(current).FileAndForget());
    }

    private void UpdateCompositor(Visual view)
    {
        compositor = ElementComposition.GetElementVisual(view)?.Compositor ?? compositor;
    }

    private async Task DisposePendingAsync(Compositor current)
    {
        List<SKImage> images;

        lock (locker)
        {
            images = pending;
            pending = [];
            scheduled = false;
        }

        await current.RequestCompositionBatchCommitAsync().Rendered;

        foreach (SKImage image in images)
        {
            image.Dispose();
        }
    }
}
