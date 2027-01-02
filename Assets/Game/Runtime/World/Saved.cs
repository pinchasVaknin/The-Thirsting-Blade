using System;
using System.IO;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// What stays when the game is closed: how the player likes it, and the scene where the story goes on. One small file beside the game's own log.
    /// The tools that measure and photograph read and write nothing, so that they are always alike and never touch the player's game.
    /// </summary>
    public static class Saved
    {
        [Serializable]
        private sealed class Sheet
        {
            public float sound = 1f, mouse = 1f;
            public bool window, learned, burns, breath;
            public string scene = "", sofar = "", known = "", pack = "", place = "", knownForest = "";
        }

        private static readonly string[] Tools = { "-selfplay", "-people", "-seats", "-pops", "-record", "-viewer", "-editor", "-editorcheck", "-sheet", "-measure", "-practice", "-banditcheck", "-forest", "-ridecheck", "-roadcheck", "-movecheck", "-tollcheck", "-chestcheck", "-campcheck", "-sandalcheck", "-bagcheck", "-chargecheck", "-bowcheck", "-hamletcheck", "-bearcheck", "-lessoncheck", "-fortcheck" };
        private static readonly string[] Alone = { "-chapter", "-menucheck" };
        private static Sheet _sheet;
        private static float _hush = 1f;

        private static bool Asked(string[] names) => Array.Exists(Environment.GetCommandLineArgs(), a => Array.IndexOf(names, a) >= 0);

        /// <summary>A tool runs that wants the world without a story.</summary>
        public static bool ToolRuns { get; } = Asked(Tools);
        /// <summary>The chapter plays itself: a key pressed by somebody at the computer must not stop it.</summary>
        public static bool PlaysItself { get; } = Asked(new[] { "-chapter", "-banditcheck", "-roadcheck", "-movecheck", "-tollcheck", "-chestcheck", "-campcheck", "-sandalcheck", "-bagcheck", "-chargecheck", "-bowcheck", "-hamletcheck", "-bearcheck", "-lessoncheck", "-fortcheck" });
        private static bool Kept { get; } = (!Asked(Tools) || Asked(new[] { "-forest" })) && !Asked(Alone); // whoever tries a fight plays, with his own mouse
        private static string Where => Path.Combine(Application.persistentDataPath, "saved.json");

        private static Sheet Now
        {
            get
            {
                if (_sheet != null) return _sheet;
                _sheet = new Sheet();
                if (!Kept || !File.Exists(Where)) return _sheet;
                try { JsonUtility.FromJsonOverwrite(File.ReadAllText(Where), _sheet); }
                catch (Exception e) { Debug.LogWarning($"What was saved cannot be read, the game starts afresh: {e.Message}"); _sheet = new Sheet(); }
                return _sheet;
            }
        }

        /// <summary>How loud everything is, 0..1.</summary>
        public static float Sound { get => Now.sound; set { Now.sound = Mathf.Clamp01(value); Hush = _hush; } }
        /// <summary>How far the view and the sword go with the mouse; 1 is the usual.</summary>
        public static float Mouse { get => Now.mouse; set => Now.mouse = Mathf.Clamp(value, .3f, 2.5f); }
        /// <summary>The straw man has taught all he can: the book over the house is gone.</summary>
        public static bool Learned { get => Now.learned; set => Now.learned = value; }
        /// <summary>The sword has shown him the burning cut: it is painted on the scroll now.</summary>
        public static bool Burns { get => Now.burns; set => Now.burns = value; }
        /// <summary>The hunter has taught him to hold his breath.</summary>
        public static bool Breath { get => Now.breath; set => Now.breath = value; }
        public static bool Window { get => Now.window; set => Now.window = value; }

        /// <summary>The story lets the world fall silent: 0 nothing is heard, 1 everything, as loud as the player likes it.</summary>
        public static float Hush { set { _hush = value; AudioListener.volume = value * Now.sound; } }

        /// <summary>Where the story goes on; null when there is nothing to go on with.</summary>
        public static Scene? Story
        {
            get => Enum.TryParse(Now.scene, out Scene scene) ? scene : (Scene?)null;
            set => Now.scene = value?.ToString() ?? "";
        }

        /// <summary>What has been done in that scene (<see cref="BlackCloth.SoFar"/>).</summary>
        public static string SoFar { get => Now.sofar; set => Now.sofar = value; }

        /// <summary>What of the land has been seen (<see cref="Explored"/>).</summary>
        public static string Known { get => Now.known; set => Now.known = value; }

        /// <summary>The same for the land of the second map.</summary>
        public static string KnownForest { get => Now.knownForest; set => Now.knownForest = value; }

        /// <summary>What he carries (<see cref="Core.Pack.Kept"/>).</summary>
        public static string Pack { get => Now.pack; set => Now.pack = value; }

        /// <summary>Where he was last while nothing held him (<see cref="Whereabouts"/>).</summary>
        public static string Place { get => Now.place; set => Now.place = value; }

        public static void Keep()
        {
            if (!Kept) return;
            try { File.WriteAllText(Where, JsonUtility.ToJson(Now, true)); }
            catch (IOException e) { Debug.LogWarning($"Cannot save: {e.Message}"); }
        }

        /// <summary>The window or the whole screen, as the player likes it.</summary>
        public static void ShowScreen()
        {
            if (!Kept) return;
            if (Window) Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
            else Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        }
    }
}
