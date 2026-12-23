using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace VideoPlayer.Core;

public sealed record TranscriptCue(TimeSpan Start, TimeSpan End, string Text);

public sealed record Transcript(IReadOnlyList<TranscriptCue> Cues, string PlainText)
{
    public static readonly Transcript Empty = new([], "");
    public bool IsTimed => Cues.Count > 0;

    /// <summary>Binary search for the cue shown at <paramref name="time"/>.</summary>
    public TranscriptCue? CueAt(TimeSpan time)
    {
        int low = 0, high = Cues.Count - 1, found = -1;
        while (low <= high)
        {
            int mid = (low + high) / 2;
            if (Cues[mid].Start <= time) { found = mid; low = mid + 1; }
            else high = mid - 1;
        }
        // Look back a few cues in case they overlap.
        for (int i = found; i >= 0 && i > found - 4; i--)
            if (time < Cues[i].End) return Cues[i];
        return null;
    }
}

public interface ITranscriptService
{
    Transcript Load(string path);
    string? FindFor(string videoPath, string language);
}

public sealed partial class TranscriptService : ITranscriptService
{
    private static readonly string[] Extensions = [".srt", ".vtt", ".txt"];

    public string? FindFor(string videoPath, string language)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(videoPath))!;
        var name = Path.GetFileNameWithoutExtension(videoPath);
        var names = new[] { $"{name}.{language}", name };
        return names.SelectMany(n => Extensions.Select(e => Path.Combine(folder, n + e)))
                    .FirstOrDefault(File.Exists);
    }

    public Transcript Load(string path) => Parse(Decode(File.ReadAllBytes(path)));

    public static string Decode(byte[] bytes)
    {
        if (bytes is [0xFF, 0xFE, ..]) return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        if (bytes is [0xFE, 0xFF, ..]) return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
        try { return new UTF8Encoding(false, true).GetString(bytes).TrimStart('\uFEFF'); }
        catch (DecoderFallbackException)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return Encoding.GetEncoding(1256).GetString(bytes); // Arabic (Windows)
        }
    }

    public static Transcript Parse(string content)
    {
        content = content.Replace("\r\n", "\n").Replace('\r', '\n');
        var cues = new List<TranscriptCue>();
        foreach (var block in BlankLines().Split(content))
        {
            var lines = block.Split('\n');
            int index = Array.FindIndex(lines, l => l.Contains("-->"));
            if (index < 0) continue;
            var times = lines[index].Split("-->");
            if (!TryTime(times[0], out var start) || !TryTime(times[1], out var end)) continue;
            var text = Tags().Replace(string.Join('\n', lines.Skip(index + 1)), "").Trim();
            if (text.Length > 0) cues.Add(new TranscriptCue(start, end, text));
        }
        return cues.Count > 0
            ? new Transcript(cues.OrderBy(c => c.Start).ToList(), "")
            : new Transcript([], content.Trim());
    }

    private static bool TryTime(string value, out TimeSpan time)
    {
        time = default;
        // VTT may add cue settings after the end time.
        var token = value.Trim().Split(' ')[0].Replace(',', '.');
        var parts = token.Split(':');
        if (parts.Length is < 2 or > 3) return false;
        double seconds = 0;
        foreach (var part in parts)
        {
            if (!double.TryParse(part, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n))
                return false;
            seconds = seconds * 60 + n;
        }
        time = TimeSpan.FromMilliseconds(Math.Round(seconds * 1000));
        return true;
    }

    [GeneratedRegex(@"\n\s*\n")] private static partial Regex BlankLines();
    [GeneratedRegex(@"<[^>]*>|\{\\[^}]*\}")] private static partial Regex Tags();
}
