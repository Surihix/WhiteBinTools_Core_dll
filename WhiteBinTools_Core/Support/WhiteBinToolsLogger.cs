namespace WhiteBinTools_Core_dll.Support
{
    public class WhiteBinToolsLogger
    {
        public static event Action<string> LogWritten;
        public static void WriteLog(string message)
        {
            Console.WriteLine(message);
            LogWritten.Invoke(message);
        }
    }
}