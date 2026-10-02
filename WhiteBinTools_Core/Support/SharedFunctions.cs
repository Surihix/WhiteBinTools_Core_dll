using WhiteBinTools_Core_dll.Support;

namespace WhiteBinTools_Core.Support
{
    internal class SharedFunctions
    {
        public static void ErrorExit(string errorMsg)
        {
            WhiteBinToolsLogger.WriteLog(errorMsg);
            throw new Exception(errorMsg);
        }


        public static void IfFileExistsDel(string filePath)
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }


        public static void IfDirExistsDel(string directoryPath)
        {
            if (Directory.Exists(directoryPath))
            {
                Directory.Delete(directoryPath, true);
            }
        }
    }
}