using System;
using System.IO;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Safe save-file writes: temp file first, then swapped in; the old file kept as a backup.
    /// A crash mid-write never leaves a half-written save. Plain file rules, tested.
    /// </summary>
    public static class SaveFileStore
    {
        public static string BackupPathOf(string path) => path + ".bak";
        public static string TempPathOf(string path) => path + ".tmp";

        /// <summary>Main file or its backup exists.</summary>
        public static bool Exists(string path) => File.Exists(path) || File.Exists(BackupPathOf(path));

        /// <summary>Write `text` to `path`; the previous file becomes the backup.</summary>
        public static void Write(string path, string text)
        {
            string temp = TempPathOf(path);
            File.WriteAllText(temp, text);

            if (!File.Exists(path)) { File.Move(temp, path); return; }
            try
            {
                File.Replace(temp, path, BackupPathOf(path));
            }
            catch (PlatformNotSupportedException)
            {
                // No atomic replace here: copy, then swap.
                File.Copy(path, BackupPathOf(path), overwrite: true);
                File.Delete(path);
                File.Move(temp, path);
            }
        }

        /// <summary>
        /// Parse the main file; on a read error, parse error or null, try the backup.
        /// Null = neither worked. `error` = why the main file was skipped.
        /// </summary>
        public static T Read<T>(string path, Func<string, T> parse, out bool usedBackup, out string error) where T : class
        {
            usedBackup = false;
            error = null;
            T data = TryParse(path, parse, ref error);
            if (data != null) return data;

            data = TryParse(BackupPathOf(path), parse, ref error);
            usedBackup = data != null;
            return data;
        }

        /// <summary>Delete main, backup and any stray temp file.</summary>
        public static void Delete(string path)
        {
            foreach (string file in new[] { path, BackupPathOf(path), TempPathOf(path) })
                if (File.Exists(file)) File.Delete(file);
        }

        private static T TryParse<T>(string file, Func<string, T> parse, ref string error) where T : class
        {
            if (!File.Exists(file)) { error ??= $"'{Path.GetFileName(file)}' missing"; return null; }
            try
            {
                T data = parse(File.ReadAllText(file));
                if (data == null) error ??= $"'{Path.GetFileName(file)}' is empty";
                return data;
            }
            catch (Exception e)
            {
                error ??= $"'{Path.GetFileName(file)}': {e.Message}";
                return null;
            }
        }
    }
}
