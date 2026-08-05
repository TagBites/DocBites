namespace DocBites
{
    internal static class FlagExtensions
    {
        public static bool FlagGetBit(this int flag, int bit)
        {
            return (flag & (1 << bit)) != 0;
        }
        public static int FlagSetBit(this int flag, int bit, bool on)
        {
            return on
                ? flag | (1 << bit)
                : flag & ~(1 << bit);
        }
    }
}
