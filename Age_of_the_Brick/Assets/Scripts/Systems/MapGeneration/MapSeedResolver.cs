using System;
using System.Globalization;

namespace AgeOfTheBrick.MapGeneration
{
    /// <summary>Turns user-entered seed text into an int seed.</summary>
    public static class MapSeedResolver
    {
        /// <summary>
        /// Empty text rolls a random seed, integer text is used as-is, any other text is hashed (FNV-1a) so the same text always gives the same map.
        /// </summary>
        /// <param name="randomSource">Source for random seeds; <c>Environment.TickCount</c> is used when null.</param>
        /// <param name="usedRandom"><c>true</c> when the seed was rolled rather than typed.</param>
        public static int Resolve(string input, Func<int> randomSource, out bool usedRandom)
        {
            string text = input == null ? string.Empty : input.Trim();
            if (text.Length == 0)
            {
                usedRandom = true;
                return randomSource != null ? randomSource() : Environment.TickCount;
            }

            usedRandom = false;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
                return number;

            return StableHash(text);
        }

        static int StableHash(string text)
        {
            unchecked
            {
                uint hash = 2166136261;
                for (int i = 0; i < text.Length; i++)
                {
                    hash ^= text[i];
                    hash *= 16777619;
                }

                return (int)hash;
            }
        }
    }
}