using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Unnamed
{
    public readonly record struct GhostFrame(Vector2 Offset, float Rotation, string Animation, int AnimationFrame, bool Flipped, bool Jetpacking);

    public static class GhostReplay
    {
        public const int FramesPerSecond = 60;
        private const string header = "x,y,rotation,animation,frame,flipped,jetpacking";

        public static GhostFrame[] Load(string replayPath)
        {
            string path = Path.Combine("Content", replayPath);
            if (!File.Exists(path))
                return Array.Empty<GhostFrame>();

            return File.ReadLines(path).Skip(1).Where((line) => !string.IsNullOrWhiteSpace(line)).Select(ParseFrame).ToArray();
        }

        public static void Save(string path, IEnumerable<GhostFrame> frames)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllLines(path, frames.Select(FormatFrame).Prepend(header));
        }

        private static GhostFrame ParseFrame(string line)
        {
            string[] values = line.Split(',');
            CultureInfo culture = CultureInfo.InvariantCulture;

            return new GhostFrame(
                new Vector2(float.Parse(values[0], culture), float.Parse(values[1], culture)),
                float.Parse(values[2], culture),
                values[3],
                int.Parse(values[4], culture),
                bool.Parse(values[5]),
                bool.Parse(values[6]));
        }

        private static string FormatFrame(GhostFrame frame)
            => FormattableString.Invariant($"{frame.Offset.X},{frame.Offset.Y},{frame.Rotation},{frame.Animation},{frame.AnimationFrame},{frame.Flipped},{frame.Jetpacking}");
    }
}
