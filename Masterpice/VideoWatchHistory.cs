namespace Masterpice;

public sealed record PlayedRange(int Start, int End);

// Times are milliseconds on the media timeline, not the current seek position.
public sealed class VideoWatchHistory
{
    public required string Source { get; init; }
    public required int Duration { get; init; }
    public DateTime Started { get; init; } = DateTime.UtcNow;
    public List<PlayedRange> Ranges { get; set; } = [];

    public bool Record(PlayedRange[] reported)
    {
        if (reported.Length > 400 || reported.Any(r => r == null || r.Start < 0 ||
            r.End <= r.Start || r.End > Duration + 50)) return false;

        var merged = new List<PlayedRange>();
        foreach (var range in Ranges.Concat(reported).OrderBy(r => r.Start))
        {
            if (merged.Count == 0 || range.Start > merged[^1].End + 1)
                merged.Add(range);
            else if (range.End > merged[^1].End)
                merged[^1] = new PlayedRange(merged[^1].Start, range.End);
        }
        // Allow native 2x playback and a small network delay, never count repeats twice.
        if (merged.Count > 400 || merged.Sum(r => r.End - r.Start) >
            (DateTime.UtcNow - Started).TotalMilliseconds * 2 + 2000) return false;
        Ranges = merged;
        return true;
    }

    public bool Complete() => Ranges.Count == 1 && Ranges[0].Start <= 1 &&
        Ranges[0].End >= Duration - Math.Min(50, Duration / 100);
}
