using System.Diagnostics;

namespace OAuth.Client.Helpers;

internal static class SystemOperations
{
    public static void OpenInBrowser(string uri)
    {
        var info = new ProcessStartInfo(uri) { UseShellExecute = true };

        Process.Start(info);
    }
}
