using System.IO;

namespace Snake_Spiel.Game;

internal static class PlayerFiles
{
    internal static string Location(string name)
    {
        bool portable = Environment.GetCommandLineArgs().Contains("--portable", StringComparer.OrdinalIgnoreCase);
        return portable
            ? Path.Combine(AppContext.BaseDirectory, "Spielstand", name)
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SnakeSpiel", name);
    }

    // Ein Abbruch während der Serialisierung darf die letzte gültige Datei nicht kürzen.
    internal static void Write(string file, string json)
    {
        string fullPath = Path.GetFullPath(file);
        string directory = Path.GetDirectoryName(fullPath)!;
        Directory.CreateDirectory(directory);
        string temp = Path.Combine(directory, Path.GetRandomFileName());
        try
        {
            File.WriteAllText(temp, json);
            File.Move(temp, fullPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}
