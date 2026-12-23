using System.Text;
using VideoPlayer.Core;
using Xunit;

public class CoreTests
{
    [Fact]
    public void ParsesSrtAndFindsCue()
    {
        var t = TranscriptService.Parse("1\r\n00:00:01,000 --> 00:00:03,000\r\n<i>Hello</i>\r\n\r\n2\r\n00:00:05,000 --> 00:00:06,000\r\nBye\r\n");
        Assert.Equal("Hello", t.CueAt(TimeSpan.FromSeconds(2))!.Text);
        Assert.Null(t.CueAt(TimeSpan.FromSeconds(4)));
    }

    [Fact]
    public void ParsesVttWithoutHours()
    {
        var t = TranscriptService.Parse("WEBVTT\n\n00:01.500 --> 00:02.000 align:start\nمرحبا");
        Assert.Equal(TimeSpan.FromSeconds(1.5), t.Cues[0].Start);
    }

    [Fact]
    public void PlainTextIsUntimed() => Assert.False(TranscriptService.Parse("just notes").IsTimed);

    [Fact]
    public void FallsBackToWindows1256()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var bytes = Encoding.GetEncoding(1256).GetBytes("مرحبا");
        Assert.Equal("مرحبا", TranscriptService.Decode(bytes));
    }

    [Fact]
    public void SettingsAreClampedAndRecentListIsCapped()
    {
        var s = new AppSettings { Opacity = 500 };
        for (int i = 0; i < 15; i++) s.AddRecent($"{i}.mp4");
        Assert.Equal(100, s.Opacity);
        Assert.Equal(10, s.RecentFiles.Count);
    }
}
