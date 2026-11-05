using Microsoft.Win32;
using System.Runtime.InteropServices;

namespace FilePort;

internal static class FileAssociation
{
    private const string ProgId = "FilePort.PrismSource";

    public static void Register()
    {
        var executable = Environment.ProcessPath
            ?? throw new InvalidOperationException("Could not determine the FilePort executable path.");
        var command = $"\"{executable}\" \"%1\"";

        using (var extensionKey = Registry.CurrentUser.CreateSubKey(@"Software\Classes\.prism"))
        {
            extensionKey.SetValue("", ProgId);
            using var openWithKey = extensionKey.CreateSubKey("OpenWithProgids");
            openWithKey.SetValue(ProgId, Array.Empty<byte>(), RegistryValueKind.None);
        }

        using (var progIdKey = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ProgId}"))
        {
            progIdKey.SetValue("", "Prism source file");
            progIdKey.SetValue("FriendlyTypeName", "Prism source file");
            using var iconKey = progIdKey.CreateSubKey("DefaultIcon");
            iconKey.SetValue("", $"\"{executable}\",0");
            using var commandKey = progIdKey.CreateSubKey(@"shell\open\command");
            commandKey.SetValue("", command);
        }

        var executableName = Path.GetFileName(executable);
        using (var appKey = Registry.CurrentUser.CreateSubKey(
                   $@"Software\Classes\Applications\{executableName}\SupportedTypes"))
        {
            appKey.SetValue(".prism", "");
        }

        using (var capabilities = Registry.CurrentUser.CreateSubKey(@"Software\FilePort\Capabilities"))
        {
            capabilities.SetValue("ApplicationName", "FilePort");
            capabilities.SetValue("ApplicationDescription", "Open Prism source files in the Prism IDE");
            using var fileAssociations = capabilities.CreateSubKey("FileAssociations");
            fileAssociations.SetValue(".prism", ProgId);
        }

        using (var registeredApps = Registry.CurrentUser.CreateSubKey(@"Software\RegisteredApplications"))
        {
            registeredApps.SetValue("FilePort", @"Software\FilePort\Capabilities");
        }

        SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
    }

    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(uint eventId, uint flags, IntPtr item1, IntPtr item2);
}
