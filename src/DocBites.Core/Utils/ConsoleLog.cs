namespace DocBites.Utils
{
    public static class ConsoleLog
    {
        public static bool IsEnabled { get; set; } = true;


        public static void WriteLine(string format, params object[] arguments)
        {
            if (IsEnabled)
                Console.WriteLine(format, arguments);
        }
    }
}
