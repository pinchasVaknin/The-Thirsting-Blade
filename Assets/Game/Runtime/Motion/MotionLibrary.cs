using System;
using System.Collections.Generic;
using System.IO;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// The corrections made in the motion editor, read once and shared by everyone in the world. A built game that still lies inside
    /// the project writes them there too, so the next build keeps them.
    /// </summary>
    public static class MotionLibrary
    {
        [Serializable] private sealed class Book { public List<MotionEdit> movements = new List<MotionEdit>(); }

        private const string FileName = "MotionEdits.json";
        private static MotionEdit[] _edits;

        private static string Path => System.IO.Path.Combine(Application.streamingAssetsPath, FileName);

        /// <summary>The next question reads the file again.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Forget() => _edits = null;

        public static bool Exists => File.Exists(Path);

        /// <summary>Null while nobody touched this movement.</summary>
        public static MotionEdit Find(Movement movement) => (_edits ??= Load())[(int)movement];

        public static void Replace(Movement movement, MotionEdit edit)
        {
            _edits ??= Load();
            _edits[(int)movement] = edit == null || edit.IsEmpty ? null : edit;
        }

        public static void Save()
        {
            var book = new Book();
            foreach (MotionEdit edit in _edits ??= Load()) if (edit != null) book.movements.Add(edit);
            string text = JsonUtility.ToJson(book);
            Write(Path, text);
            string project = ProjectFolder();
            if (project != null) Write(System.IO.Path.Combine(project, "StreamingAssets", FileName), text);
        }

        /// <summary>Keeps the state before this session next to the file.</summary>
        public static void KeepBackup()
        {
            if (File.Exists(Path)) File.Copy(Path, Path + ".before", true);
        }

        private static MotionEdit[] Load()
        {
            var edits = new MotionEdit[Movements.Count];
            if (!File.Exists(Path)) return edits;
            try
            {
                foreach (MotionEdit edit in JsonUtility.FromJson<Book>(File.ReadAllText(Path)).movements)
                {
                    foreach (MotionKey key in edit.keys) Array.Resize(ref key.values, Movements.Channels); // older files know no fingers
                    if (Enum.TryParse(edit.movement, out Movement movement)) edits[(int)movement] = edit;
                }
            }
            catch (Exception e) { Debug.LogWarning($"{FileName} cannot be read: {e.Message}"); }
            return edits;
        }

        private static void Write(string path, string text)
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            File.WriteAllText(path + ".new", text); // a crash while writing must not cost the old file
            if (File.Exists(path)) File.Delete(path);
            File.Move(path + ".new", path);
        }

        private static string ProjectFolder()
        {
            for (DirectoryInfo at = new DirectoryInfo(Application.dataPath).Parent; at != null; at = at.Parent)
                if (Directory.Exists(System.IO.Path.Combine(at.FullName, "Assets", "Game"))) return System.IO.Path.Combine(at.FullName, "Assets");
            return null;
        }
    }
}
