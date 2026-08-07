namespace DocBites.Utils
{
    internal static class FlagExtensions
    {
        extension(int flag)
        {
            public bool FlagGetBit(int bit)
            {
                return (flag & (1 << bit)) != 0;
            }
            public int FlagSetBit(int bit, bool on)
            {
                return on
                    ? flag | (1 << bit)
                    : flag & ~(1 << bit);
            }
        }
    }
}
