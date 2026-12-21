#nullable enable
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace skgo;

/// <summary>Finds and reads settings.json.</summary>
public static class SettingsFile
{
    private const string FileName = "settings.json";

    /// <summary>
    /// The project's own file when running from its build folder, so edits apply without
    /// rebuilding. Otherwise the copy next to the executable.
    /// </summary>
    public static string FindPath(string baseDirectory)
    {
        for (DirectoryInfo? dir = new(baseDirectory); dir != null; dir = dir.Parent)
        {
            string path = Path.Combine(dir.FullName, FileName);
            if (File.Exists(Path.Combine(dir.FullName, "Skgo.csproj")) && File.Exists(path)) return path;
        }
        return Path.Combine(baseDirectory, FileName);
    }

    /// <summary>Like <see cref="GameConfig.Load"/>, but reports a mistake or unreadable file instead of throwing.</summary>
    public static bool TryLoad(string path, [NotNullWhen(true)] out GameConfig? config, [NotNullWhen(false)] out string? error)
    {
        try
        {
            config = GameConfig.Load(path);
            error = null;
            return true;
        }
        catch (Exception e) when (e is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            config = null;
            error = e.Message;
            return false;
        }
    }
}
