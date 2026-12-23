using LibVLCSharp.Shared;
using VlcPlayer = LibVLCSharp.Shared.MediaPlayer;
using VlcMedia = LibVLCSharp.Shared.Media;

namespace VideoPlayer.Ui.Services;

public interface IPlaybackService : IDisposable
{
    VlcPlayer Player { get; }
    void Open(string path, TimeSpan start);
    void TogglePause();
    void Stop();
    void Seek(TimeSpan time);
}

public sealed class PlaybackService : IPlaybackService
{
    private readonly LibVLC _vlc;
    private VlcMedia? _media;
    public VlcPlayer Player { get; }

    public PlaybackService()
    {
        LibVLCSharp.Shared.Core.Initialize();
        // The app draws its own transcript, so VLC must not load subtitles itself.
        _vlc = new LibVLC("--no-sub-autodetect-file", "--no-video-title-show");
        Player = new VlcPlayer(_vlc) { EnableKeyInput = false, EnableMouseInput = false };
    }

    public void Open(string path, TimeSpan start)
    {
        _media?.Dispose();
        _media = new VlcMedia(_vlc, path, FromType.FromPath);
        if (start > TimeSpan.Zero)
            _media.AddOption(FormattableString.Invariant($":start-time={start.TotalSeconds}"));
        Player.Play(_media);
    }

    public void TogglePause()
    {
        if (Player.IsPlaying) { Player.SetPause(true); return; }
        if (Player.State == VLCState.Ended) Player.Stop();
        if (_media != null) Player.Play();
    }

    public void Stop() => Player.Stop();

    public void Seek(TimeSpan time)
    {
        if (Player.Length <= 0) return;
        Player.Time = Math.Clamp((long)time.TotalMilliseconds, 0, Player.Length);
    }

    public void Dispose()
    {
        Player.Stop();
        Player.Dispose();
        _media?.Dispose();
        _vlc.Dispose();
    }
}
