namespace TagBites
{
    internal static class FlagExtensions
    {
        public static bool FlagGetBit(this int flag, int bit)
        {
            return (flag & (1 << bit)) != 0;
        }
        public static byte FlagSetBit(this int flag, int bit, bool on)
        {
            return on
                ? (byte)(flag | (1 << bit))
                : (byte)(flag & ~(1 << bit));
        }
    }
}
