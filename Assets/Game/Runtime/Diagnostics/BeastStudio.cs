using System;
using System.IO;
using System.Linq;
using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Game
{
    /// <summary>
    /// Started with "-beasts": the bear and the wolf on a ground with a one-metre grid, half of it uneven, to be led with the keys and looked at from every side.
    /// "-beasts &lt;folder&gt;" writes pictures of every movement and a report for each instead, and quits; FAILED must be 0 four times in beasts.txt.
    /// </summary>
    public sealed class BeastStudio : MonoBehaviour
    {
        public const string SceneName = "BeastStudio";
        private const float Ring = 34f;
        private static readonly float[] Speeds = { 1f, .5f, .25f, .1f };
        private static readonly (Key key, BeastDeed deed)[] Deeds =
        {
            (Key.Q, BeastDeed.Sniff), (Key.E, BeastDeed.Listen), (Key.R, BeastDeed.Howl), (Key.R, BeastDeed.Roar), (Key.F, BeastDeed.Rear), (Key.G, BeastDeed.Strike),
            (Key.F, BeastDeed.Snap), (Key.G, BeastDeed.Leap), (Key.H, BeastDeed.Hit), (Key.X, BeastDeed.Die)
        };

        [SerializeField] private BeastBody[] beasts;
        [SerializeField] private Camera view;
        [SerializeField] private Material floor;

        private int _which, _slow;
        private float _yaw = 115f, _pitch = 9f, _distance = 4.6f;
        private bool _still, _turnsAlong = true, _round;
        private HorsePace _pace;
        private Vector3 _middle;
        private GUIStyle _text;

        private BeastBody Beast => beasts[_which];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OpenIfAsked()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-beasts") < 0 || SceneManager.GetActiveScene().name == SceneName) return;
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects()) root.SetActive(false); // the world must not start loading
            SceneManager.LoadScene(SceneName);
        }

        private void Start()
        {
            HorseStudio.MakeGround(floor);
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-beasts");
            if (at >= 0 && at + 1 < args.Length && !args[at + 1].StartsWith("-"))
            {
                Try(beasts, view, args[at + 1]);
                Application.Quit();
                return;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            for (int i = 0; i < beasts.Length; i++) { beasts[i].Motor.Place(new Vector3(-Ring + i * 3.2f, 0f, 0f), 0f); beasts[i].Wake(); }
            _middle = Beast.transform.position + Vector3.up * .7f;
        }

        /// <summary>Everything on even ground, with pictures, and once more on uneven ground, for each of them.</summary>
        /// <param name="only">Only these parts are photographed; null all.</param>
        public static string Try(BeastBody[] beasts, Camera view, string folder, string[] only = null)
        {
            string report = "";
            foreach (BeastBody beast in beasts)
            {
                string name = beast.Definition.kind.ToString();
                foreach (BeastBody other in beasts) if (other != beast) other.Motor.Place(new Vector3(160f, 0f, -160f), 0f);
                var even = new BeastTrial(beast);
                report += $"{name.ToUpperInvariant()} ON EVEN GROUND: " + even.Run(new Vector3(-60f, 0f, -150f), 0f, BeastTrial.Course(beast.Definition.kind), view, $"{folder}/{name}", "", only) + "\n";
                var uneven = new BeastTrial(beast);
                BeastTrial.Part[] some = BeastTrial.Course(beast.Definition.kind).Select(p => p.Name == "walk" || p.Name == "gallop" || p.Name == "die" ? p : p.Unseen()).ToArray();
                report += $"{name.ToUpperInvariant()} ON UNEVEN GROUND: " + uneven.Run(new Vector3(-30f, 0f, 60f), 90f, some, view, $"{folder}/{name}", "uneven_", only) + "\n";
            }
            Directory.CreateDirectory(folder);
            File.WriteAllText(folder + "/beasts.txt", report);
            return report;
        }

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keys == null || mouse == null) return;
            if (keys.escapeKey.wasPressedThisFrame) Application.Quit();
            if (keys.spaceKey.wasPressedThisFrame) _still = !_still;
            if (keys.tabKey.wasPressedThisFrame) _slow = (_slow + 1) % Speeds.Length;
            if (keys.cKey.wasPressedThisFrame) _turnsAlong = !_turnsAlong;
            if (keys.enterKey.wasPressedThisFrame) _round = !_round;
            if (keys.bKey.wasPressedThisFrame) { Beast.Motor.Want(0f, 0f); Beast.Stalks = Beast.Threatens = false; _which = (_which + 1) % beasts.Length; _pace = HorsePace.Stand; }
            Time.timeScale = _still ? 0f : Speeds[_slow];

            BeastBody beast = Beast;
            if (keys.digit1Key.wasPressedThisFrame) _pace = HorsePace.Stand;
            if (keys.digit2Key.wasPressedThisFrame) _pace = HorsePace.Walk;
            if (keys.digit3Key.wasPressedThisFrame) _pace = HorsePace.Trot;
            if (keys.digit4Key.wasPressedThisFrame) _pace = HorsePace.Gallop;
            if (keys.zKey.wasPressedThisFrame) beast.Stalks = !beast.Stalks;
            if (keys.tKey.wasPressedThisFrame) beast.Threatens = !beast.Threatens;
            foreach ((Key key, BeastDeed deed) in Deeds)
            {
                if (!keys[key].wasPressedThisFrame || !BeastActs.Can(beast.Definition.kind, deed)) continue;
                if (beast.IsDead) { if (deed == BeastDeed.Die) { beast.Forget(); _pace = HorsePace.Stand; } continue; }
                if (deed != BeastDeed.Hit && deed != BeastDeed.Leap) _pace = HorsePace.Stand; // it stands for it
                beast.Do(deed, keys.leftShiftKey.isPressed);
            }
            float side = (keys.rightArrowKey.isPressed || keys.dKey.isPressed ? 1f : 0f) - (keys.leftArrowKey.isPressed || keys.aKey.isPressed ? 1f : 0f), turn = side * 65f;
            if (_round && side == 0f && _pace != HorsePace.Stand)
            {
                // Round a great ring that lies half on even and half on uneven ground.
                Vector3 out_ = beast.transform.position;
                out_.y = 0f;
                float gap = out_.magnitude - Ring;
                Vector3 goal = Vector3.Cross(Vector3.up, out_.normalized) - out_.normalized * Mathf.Clamp(gap * .12f, -.9f, .9f);
                turn = Vector3.SignedAngle(beast.transform.forward, goal, Vector3.up) * 1.6f + beast.Motor.Speed / Ring * Mathf.Rad2Deg;
            }
            beast.Motor.Want(beast.IsDead ? 0f : beast.Stalks && _pace != HorsePace.Stand ? beast.Definition.stalks : beast.Definition.paces.Speed(_pace), beast.IsDead ? 0f : turn);
            if (mouse.leftButton.isPressed || mouse.rightButton.isPressed)
            {
                Vector2 moved = mouse.delta.ReadValue();
                _yaw += moved.x * .3f;
                _pitch = Mathf.Clamp(_pitch - moved.y * .2f, -4f, 85f);
            }
            _distance = Mathf.Clamp(_distance * Mathf.Exp(-Mathf.Clamp(mouse.scroll.ReadValue().y, -1f, 1f) * .12f), .9f, 30f);
        }

        private void LateUpdate()
        {
            Transform t = Beast.transform;
            Vector3 middle = t.position + Vector3.up * .7f;
            _middle = (middle - _middle).magnitude > 2f ? middle : new Vector3(middle.x, Mathf.Lerp(_middle.y, middle.y, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime)), middle.z);
            Quaternion around = Quaternion.Euler(_pitch, _yaw + (_turnsAlong ? t.eulerAngles.y : 0f), 0f);
            Vector3 eye = _middle - around * Vector3.forward * _distance;
            eye.y = Mathf.Max(eye.y, HorseStudio.Height(eye.x, eye.z) + .15f);
            view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(_middle - eye));
        }

        private void OnGUI()
        {
            _text ??= new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(14, Screen.height / 52) };
            float line = _text.fontSize * 1.5f;
            void Say(float row, string text) => GUI.Label(new Rect(20f, 14f + row * line, Screen.width - 40f, line * 1.2f), text, _text);
            BeastBody beast = Beast;
            bool bear = beast.Definition.kind == BeastKind.Bear;
            Say(0, $"{beast.Definition.kind}:  {(beast.Act != null ? beast.Act.Name : beast.Gait.Pace.ToString())}   {beast.Motor.Speed:0.0} m/s   time x{(_still ? 0f : Speeds[_slow])}{(beast.Stalks ? "   stalking" : "")}{(beast.Threatens ? "   threatening" : "")}");
            Say(1, $"B the other animal    1 stand   2 walk   3 {(bear ? "amble" : "trot")}   4 run   arrows turn   Enter: goes round by itself");
            Say(2, bear ? "Q sniff   R roar   F rear up   G strike (Shift: left)   T threaten   Z low   H is hit (Shift: left)   X dies, again: stands up" : "Q sniff   E listen   R howl   Z stalk   T snarl   F snap   G leap   H is hit (Shift: left)   X dies, again: stands up");
            Say(3, "Mouse: hold and drag looks around, wheel nearer   C camera turns along or not   Tab slower   Space stops time   Esc ends");
        }
    }
}
