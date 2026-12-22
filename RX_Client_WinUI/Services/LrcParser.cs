using System.Text.RegularExpressions;

namespace RX_Client_WinUI.Services
{
    public sealed record LrcLine(TimeSpan? Time, string Text);

    public static partial class LrcParser
    {
        [GeneratedRegex(@"^\[(\d{1,2}):(\d{2})(?:\.(\d{1,3}))?\]\s*(.*)$")]
        private static partial Regex LineRegex();

        public static (bool Synced, List<LrcLine> Lines) Parse(string? raw)
        {
            var list = new List<LrcLine>();
            if (string.IsNullOrWhiteSpace(raw)) return (false, list);

            bool synced = false;
            foreach (var rawLine in raw.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None))
            {
                var trimmed = rawLine.Trim();
                if (string.IsNullOrEmpty(trimmed))
                {
                    list.Add(new LrcLine(null, string.Empty));
                    continue;
                }

                var m = LineRegex().Match(trimmed);
                if (m.Success)
                {
                    synced = true;
                    int mins = int.Parse(m.Groups[1].Value);
                    int secs = int.Parse(m.Groups[2].Value);
                    string msStr = m.Groups[3].Success ? m.Groups[3].Value.PadRight(3, '0')[..3] : "0";
                    var time = TimeSpan.FromMinutes(mins) + TimeSpan.FromSeconds(secs) + TimeSpan.FromMilliseconds(int.Parse(msStr));
                    list.Add(new LrcLine(time, m.Groups[4].Value));
                }
                else
                {
                    list.Add(new LrcLine(null, trimmed));
                }
            }

            return (synced, list);
        }

        public static int FindActiveIndex(List<LrcLine> lines, TimeSpan current)
        {
            int active = -1;
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].Time.HasValue && lines[i].Time!.Value <= current + TimeSpan.FromMilliseconds(150))
                    active = i;
            }
            return active;
        }
    }
}
