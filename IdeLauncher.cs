using System.Diagnostics;

namespace FilePort;

internal static class IdeLauncher
{
    public static void OpenInIde(string filePath)
    {
        var fullPath = Path.GetFullPath(filePath);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("The selected Prism file does not exist.", fullPath);
        }

        if (!string.Equals(Path.GetExtension(fullPath), ".prism", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("FilePort opens .prism files only.");
        }

        var idePath = FindIdeScript()
            ?? throw new FileNotFoundException(
                "Could not locate Prism\\prism_ide.py. Keep FilePort alongside the Prism installation.");
        var python = FindPython()
            ?? throw new FileNotFoundException(
                "Python 3 with Tkinter was not found. Install Python, or keep FilePort beside a Prism installation with its launcher.");

        var startInfo = new ProcessStartInfo
        {
            FileName = python.Executable,
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(fullPath)!
        };
        if (python.IsLauncher)
        {
            startInfo.ArgumentList.Add("-3");
        }
        startInfo.ArgumentList.Add(idePath);
        startInfo.ArgumentList.Add("--open-file");
        startInfo.ArgumentList.Add(fullPath);
        using var process = Process.Start(startInfo);
        if (process is null)
        {
            throw new InvalidOperationException("Windows could not start the Prism IDE.");
        }
    }

    private static string? FindIdeScript()
    {
        var searchRoots = new[]
        {
            AppContext.BaseDirectory,
            Environment.CurrentDirectory
        };

        foreach (var root in searchRoots)
        {
            var directory = new DirectoryInfo(root);
            for (var depth = 0; directory is not null && depth < 8; depth++, directory = directory.Parent)
            {
                var candidates = new[]
                {
                    Path.Combine(directory.FullName, "Prism", "prism_ide.py"),
                    Path.Combine(directory.FullName, "prism_ide.py")
                };
                var found = candidates.FirstOrDefault(File.Exists);
                if (found is not null)
                {
                    return found;
                }
            }
        }

        return null;
    }

    private static (string Executable, bool IsLauncher)? FindPython()
    {
        foreach (var name in new[] { "pythonw.exe", "python.exe", "pyw.exe", "py.exe" })
        {
            var executable = FindOnPath(name);
            if (executable is not null)
            {
                return (executable, name.Equals("py.exe", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("pyw.exe", StringComparison.OrdinalIgnoreCase));
            }
        }
        return null;
    }

    private static string? FindOnPath(string executableName)
    {
        var path = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        foreach (var directory in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = Path.Combine(directory.Trim('"'), executableName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }
        return null;
    }
}
