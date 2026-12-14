using AudioToolbox;
using AVFoundation;
using Foundation;
using NAudio.Wave;
using UIKit;

namespace Gallean.Client.iOS;

/// <summary>
/// Plays 32-bit float PCM from NAudio through an iOS <see cref="OutputAudioQueue"/>.
/// </summary>
internal sealed unsafe class IosAudioPlayer : IWavePlayer
{
    private const int BufferCount = 3;
    private const int BufferMilliseconds = 20;

    private readonly object gate = new();
    private readonly List<NSObject> observers = [];
    private IWaveProvider? source;
    private OutputAudioQueue? queue;
    private bool queueStarted;
    private float volume = 1;

    // Read on the audio thread, which must not take the gate: stopping the queue waits for that thread while holding it.
    private volatile bool stopRequested;

    public event EventHandler<StoppedEventArgs>? PlaybackStopped;

    public PlaybackState PlaybackState { get; private set; } = PlaybackState.Stopped;

    public WaveFormat OutputWaveFormat => source?.WaveFormat ?? throw new InvalidOperationException("Not initialized.");

    public float Volume
    {
        get => volume;
        set
        {
            lock (gate)
            {
                volume = Math.Clamp(value, 0, 1);

                if (queue is not null)
                {
                    queue.Volume = volume;
                }
            }
        }
    }

    public void Init(IWaveProvider waveProvider)
    {
        WaveFormat format = waveProvider.WaveFormat;

        if (format.Encoding != WaveFormatEncoding.IeeeFloat || format.BitsPerSample != 32)
        {
            throw new ArgumentException("Only 32-bit float PCM is supported.", nameof(waveProvider));
        }

        if (format.Channels is not (1 or 2))
        {
            throw new ArgumentException("Only mono and stereo are supported.", nameof(waveProvider));
        }

        lock (gate)
        {
            source = waveProvider;

            queue = CreateQueue(format);
        }

        // The system stops the queue for calls, Siri and in the background, and does not always start it again.
        observers.Add(AVAudioSession.Notifications.ObserveInterruption((_, e) =>
        {
            if (e.InterruptionType == AVAudioSessionInterruptionType.Ended)
            {
                Resume();
            }
        }));
        observers.Add(UIApplication.Notifications.ObserveDidBecomeActive((_, _) => Resume()));
        observers.Add(AVAudioSession.Notifications.ObserveMediaServicesWereReset((_, _) => Recreate()));
    }

    public void Play()
    {
        lock (gate)
        {
            if (queue is null)
            {
                throw new InvalidOperationException("Not initialized.");
            }

            if (PlaybackState != PlaybackState.Playing)
            {
                stopRequested = false;
                PlaybackState = PlaybackState.Playing;

                // The system refuses the session while the app is not in front, for example when the player leaves
                // during startup. The sound then starts when the app becomes active.
                if (TryActivateSession())
                {
                    StartQueue();
                }
            }
        }
    }

    public void Pause()
    {
        lock (gate)
        {
            if (PlaybackState == PlaybackState.Playing)
            {
                queue?.Pause();
                PlaybackState = PlaybackState.Paused;
            }
        }
    }

    public void Stop()
    {
        lock (gate)
        {
            if (PlaybackState == PlaybackState.Stopped)
            {
                return;
            }

            stopRequested = true;
            queue?.Stop(immediate: true);
            queueStarted = false;
            PlaybackState = PlaybackState.Stopped;
        }

        PlaybackStopped?.Invoke(this, new StoppedEventArgs());
    }

    public void Dispose()
    {
        foreach (NSObject observer in observers)
        {
            observer.Dispose();
        }

        observers.Clear();

        lock (gate)
        {
            stopRequested = true;
            PlaybackState = PlaybackState.Stopped;
            queue?.Stop(immediate: true);
            queue?.Dispose();
            queue = null;
            queueStarted = false;
        }
    }

    private OutputAudioQueue CreateQueue(WaveFormat format)
    {
        OutputAudioQueue result = new(new AudioStreamBasicDescription
        {
            Format = AudioFormatType.LinearPCM,
            FormatFlags = AudioFormatFlags.IsFloat | AudioFormatFlags.IsPacked,
            SampleRate = format.SampleRate,
            ChannelsPerFrame = format.Channels,
            BitsPerChannel = format.BitsPerSample,
            BytesPerFrame = format.BlockAlign,
            FramesPerPacket = 1,
            BytesPerPacket = format.BlockAlign
        });

        result.BufferCompleted += OnBufferCompleted;
        result.Volume = volume;

        return result;
    }

    /// <summary>
    /// Starts or resumes the queue. The first start also fills the buffers that then circulate through the callback.
    /// </summary>
    private void StartQueue()
    {
        if (!queueStarted)
        {
            int frameBytes = OutputWaveFormat.BlockAlign;
            int bufferBytes = OutputWaveFormat.AverageBytesPerSecond * BufferMilliseconds / 1000 / frameBytes * frameBytes;

            for (int i = 0; i < BufferCount; i++)
            {
                ThrowIfFailed(queue!.AllocateBuffer(bufferBytes, out AudioQueueBuffer* buffer));
                FillAndEnqueue(queue, buffer);
            }

            queueStarted = true;
        }

        ThrowIfFailed(queue!.Start());
    }

    private void Resume()
    {
        lock (gate)
        {
            if (PlaybackState != PlaybackState.Playing || queue is null)
            {
                return;
            }

            // When another app still holds the audio, the next interruption end or activation tries again.
            if (TryActivateSession())
            {
                try
                {
                    StartQueue();
                }
                catch (InvalidOperationException)
                {
                    // The queue can fail right after an interruption; the next activation tries again.
                }
            }
        }
    }

    private static bool TryActivateSession()
    {
        AVAudioSession session = AVAudioSession.SharedInstance();

        // The category for games: it follows silent mode and stops the music of other apps.
        ThrowIfError(session.SetCategory(AVAudioSessionCategory.SoloAmbient));

        return session.SetActive(true) is null;
    }

    /// <summary>
    /// Replaces the queue after the system audio service restarts, which makes all earlier audio objects invalid.
    /// </summary>
    private void Recreate()
    {
        lock (gate)
        {
            if (queue is null || source is null)
            {
                return;
            }

            queue.Dispose();
            queue = CreateQueue(source.WaveFormat);
            queueStarted = false;
        }

        Resume();
    }

    private void OnBufferCompleted(object? sender, BufferCompletedEventArgs e)
    {
        if (stopRequested)
        {
            return;
        }

        try
        {
            FillAndEnqueue((OutputAudioQueue)sender!, e.UnsafeBuffer);
        }
        catch (Exception ex)
        {
            OnEnded(ex);
        }
    }

    private void FillAndEnqueue(OutputAudioQueue target, AudioQueueBuffer* buffer)
    {
        int read = source!.Read(new Span<byte>((void*)buffer->AudioData, (int)buffer->AudioDataBytesCapacity));

        if (read > 0)
        {
            buffer->AudioDataByteSize = (uint)read;
            ThrowIfFailed(target.EnqueueBuffer(buffer, []));
        }
        else
        {
            OnEnded(null);
        }
    }

    private void OnEnded(Exception? exception)
    {
        if (!stopRequested)
        {
            stopRequested = true;
            PlaybackState = PlaybackState.Stopped;
            PlaybackStopped?.Invoke(this, new StoppedEventArgs(exception));
        }
    }

    private static void ThrowIfFailed(AudioQueueStatus status)
    {
        if (status != AudioQueueStatus.Ok)
        {
            throw new InvalidOperationException($"The audio queue failed with status {status}.");
        }
    }

    private static void ThrowIfError(NSError? error)
    {
        if (error is not null)
        {
            throw new InvalidOperationException($"The audio session failed: {error.LocalizedDescription}");
        }
    }
}
