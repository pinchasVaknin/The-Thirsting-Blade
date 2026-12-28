using System;
using System.IO;
using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Game
{
    /// <summary>
    /// Started with "-horse": the riding horse on a ground with a one-metre grid, half of it uneven, to be looked at from every side. It shows its paces by itself or is led with
    /// the keys. "-horse &lt;folder&gt;" writes pictures of every pace and a report instead, and quits; FAILED must be 0 in both reports.
    /// </summary>
    public sealed class HorseStudio : MonoBehaviour
    {
        public const string SceneName = "HorseStudio";
        private const float Ground = 340f, Ring = 34f;
        private static readonly (HorsePace pace, float seconds)[] Show = { (HorsePace.Stand, 9f), (HorsePace.Walk, 14f), (HorsePace.Trot, 13f), (HorsePace.Gallop, 16f), (HorsePace.Walk, 7f), (HorsePace.Stand, 7f), (HorsePace.Gallop, 12f), (HorsePace.Trot, 8f) };
        private static readonly float[] Speeds = { 1f, .5f, .25f, .1f };

        [SerializeField] private HorseBody horse;
        [SerializeField] private Camera view;
        [SerializeField] private Material floor;

        private float _yaw = 90f, _pitch = 8f, _distance = 6.5f, _time;
        private int _part, _slow;
        private bool _led, _still, _holdsAngle = true;
        private HorsePace _pace;
        private Vector3 _middle;
        private GUIStyle _text;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OpenIfAsked()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-horse") < 0 || SceneManager.GetActiveScene().name == SceneName) return;
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects()) root.SetActive(false); // the world must not start loading
            SceneManager.LoadScene(SceneName);
        }

        private void Start()
        {
            MakeGround(floor);
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-horse");
            if (at >= 0 && at + 1 < args.Length && !args[at + 1].StartsWith("-"))
            {
                Try(horse, view, args[at + 1]);
                Application.Quit();
                return;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            horse.Motor.Place(new Vector3(-Ring, 0f, 0f), 0f);
            horse.Wake();
            _middle = horse.transform.position + Vector3.up * .95f;
        }

        /// <summary>The whole course on even ground, with pictures, and on uneven ground.</summary>
        public static string Try(HorseBody horse, Camera view, string folder)
        {
            var even = new HorseTrial(horse, true);
            string report = "EVEN GROUND: " + even.Run(new Vector3(-60f, 0f, -150f), 0f, HorseTrial.Course, view, folder);
            var uneven = new HorseTrial(horse, true);
            var some = Array.ConvertAll(HorseTrial.Course, p => new HorseTrial.Part(p.Name, p.Name == "stand" ? 2f : p.Seconds, p.Pace, p.Turn, p.Name == "walk" || p.Name == "gallop" || p.Name == "halt" ? 1f : -1f));
            report += "UNEVEN GROUND: " + uneven.Run(new Vector3(-10f, 0f, 60f), 90f, some, view, folder, "uneven_");
            File.WriteAllText(folder + "/horse.txt", report);
            return report;
        }

        /// <summary>Level towards the south, uneven towards the north: slopes, humps and hollows.</summary>
        public static float Height(float x, float z)
        {
            float rough = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5f, 22f, z));
            return rough * (.30f * Mathf.Sin(x * .23f + .5f) * Mathf.Sin(z * .19f) + .10f * Mathf.Sin(z * .83f + x * .3f) + .045f * Mathf.Sin(x * 1.9f + z * .9f));
        }

        public static GameObject MakeGround(Material floor)
        {
            const int cells = (int)Ground;
            var at = new Vector3[(cells + 1) * (cells + 1)];
            var uv = new Vector2[at.Length];
            var faces = new int[cells * cells * 6];
            for (int z = 0, i = 0; z <= cells; z++) for (int x = 0; x <= cells; x++, i++)
            {
                (float px, float pz) = (x - Ground / 2f, z - Ground / 2f);
                at[i] = new Vector3(px, Height(px, pz), pz);
                uv[i] = new Vector2(px, pz);
            }
            for (int z = 0, f = 0; z < cells; z++) for (int x = 0; x < cells; x++)
            {
                int a = z * (cells + 1) + x, b = a + cells + 1;
                foreach (int corner in new[] { a, b, a + 1, a + 1, b, b + 1 }) faces[f++] = corner;
            }
            var mesh = new Mesh { name = "Ground", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = at, uv = uv, triangles = faces };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            var ground = new GameObject("Ground");
            ground.AddComponent<MeshFilter>().sharedMesh = mesh;
            var grid = new Texture2D(128, 128, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) grid.SetPixel(x, y, x < 2 || y < 2 ? new Color(.45f, .45f, .45f) : Color.white);
            grid.Apply();
            var material = new Material(floor) { mainTexture = grid };
            material.SetTexture("_BaseMap", grid);
            ground.AddComponent<MeshRenderer>().sharedMaterial = material;
            ground.AddComponent<MeshCollider>().sharedMesh = mesh;
            Physics.SyncTransforms();
            return ground;
        }

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keys == null || mouse == null) return;
            if (keys.escapeKey.wasPressedThisFrame) Application.Quit();
            if (keys.spaceKey.wasPressedThisFrame) _still = !_still;
            if (keys.tabKey.wasPressedThisFrame) _slow = (_slow + 1) % Speeds.Length;
            if (keys.cKey.wasPressedThisFrame) _holdsAngle = !_holdsAngle;
            if (keys.enterKey.wasPressedThisFrame) _led = false;
            Time.timeScale = _still ? 0f : Speeds[_slow];

            HorsePace? asked = keys.digit1Key.wasPressedThisFrame ? HorsePace.Stand : keys.digit2Key.wasPressedThisFrame ? HorsePace.Walk : keys.digit3Key.wasPressedThisFrame ? HorsePace.Trot : keys.digit4Key.wasPressedThisFrame ? HorsePace.Gallop : (HorsePace?)null;
            float side = (keys.rightArrowKey.isPressed || keys.dKey.isPressed ? 1f : 0f) - (keys.leftArrowKey.isPressed || keys.aKey.isPressed ? 1f : 0f);
            if (asked != null || side != 0f && !_led) { _pace = asked ?? _pace; _led = true; }
            float turn = side * 60f;
            Transform t = horse.transform;
            if (!_led)
            {
                _time += Time.deltaTime;
                if (_time > Show[_part].seconds) { _time = 0f; _part = (_part + 1) % Show.Length; }
                _pace = Show[_part].pace;
                // Round a great ring that lies half on even and half on uneven ground.
                Vector3 out_ = t.position;
                out_.y = 0f;
                float gap = out_.magnitude - Ring;
                Vector3 goal = Vector3.Cross(Vector3.up, out_.normalized) - out_.normalized * Mathf.Clamp(gap * .12f, -.9f, .9f);
                turn = _pace == HorsePace.Stand ? 0f : Vector3.SignedAngle(t.forward, goal, Vector3.up) * 1.6f + horse.Motor.Speed / Ring * Mathf.Rad2Deg;
            }
            horse.Motor.Want(horse.Motor.Definition.paces.Speed(_pace), turn);
            if (mouse.leftButton.isPressed || mouse.rightButton.isPressed)
            {
                Vector2 moved = mouse.delta.ReadValue();
                _yaw += moved.x * .3f;
                _pitch = Mathf.Clamp(_pitch - moved.y * .2f, -4f, 85f);
            }
            _distance = Mathf.Clamp(_distance * Mathf.Exp(-Mathf.Clamp(mouse.scroll.ReadValue().y, -1f, 1f) * .12f), 1.6f, 30f);
        }

        private void LateUpdate()
        {
            Transform t = horse.transform;
            Vector3 middle = t.position + Vector3.up * .95f;
            _middle = new Vector3(middle.x, Mathf.Lerp(_middle.y, middle.y, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime)), middle.z);
            Quaternion around = Quaternion.Euler(_pitch, _yaw + (_holdsAngle ? t.eulerAngles.y : 0f), 0f);
            Vector3 eye = _middle - around * Vector3.forward * _distance;
            eye.y = Mathf.Max(eye.y, Height(eye.x, eye.z) + .15f);
            view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(_middle - eye));
        }

        private void OnGUI()
        {
            _text ??= new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(14, Screen.height / 50) };
            float line = _text.fontSize * 1.5f;
            void Say(float row, string text) => GUI.Label(new Rect(20f, 14f + row * line, Screen.width - 40f, line * 1.2f), text, _text);
            Say(0, $"{(_led ? "Led by you" : "Shows by itself")}:  {horse.Gait.Pace}   {horse.Motor.Speed:0.0} m/s   time x{(_still ? 0f : Speeds[_slow])}");
            Say(1, "1 stand   2 walk   3 trot   4 gallop   arrows turn   Enter: by itself again");
            Say(2, "Mouse: hold and drag looks around, wheel nearer   C camera turns along or not   Tab slower   Space stops time   Esc ends");
        }
    }
}
