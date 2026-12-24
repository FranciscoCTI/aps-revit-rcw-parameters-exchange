using System.IO;

namespace GHD_RevitTemplateAutomation.RevitShared.Helpers
{
    internal static class FileHelpers
    {
        internal static void CloseStream(string loggerPath)
        {
            FileStream stream = null;

            try
            {
                stream = new FileStream(loggerPath, FileMode.Open);
            }
            finally
            {
                stream?.Dispose();
                stream?.Close();
            }
        }

        internal static bool IsFileAvailable(string path)
        {
            if (!File.Exists(path)) return false; // or true depending on your scenario

            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    return true; // got exclusive lock; it's available
            }
            catch (IOException)
            {
                return false; // someone else holds it
            }
        }

    }
}
