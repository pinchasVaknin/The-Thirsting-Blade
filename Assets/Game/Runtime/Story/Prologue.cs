using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Game
{
    /// <summary>
    /// The night at the gate, before the game: Ren, fourteen, opens the gate for five covered people, is closing it behind them when he hears steel, and comes for the end. A scene of its own, loaded far away from the
    /// valley, filmed from here and thrown away. It shows only what Ren saw; nothing in it may tell more (Docs/Story.md).
    /// </summary>
    public sealed class Prologue : MonoBehaviour
    {
        public const string SceneName = "Prologue";

        /// <summary>When each shot begins, seconds, and the end.</summary>
        private const float Opens = 6.2f, Closes = 16.9f, Hears = 22.4f, Runs = 27.2f, Sees = 30.2f, Lies = 35.9f, Takes = 40.9f, Flees = 46.7f, End = 51.7f;
        /// <summary>Within the closing of the gate: when the first leaf is shut, when he is at the other one. That one stays half open.</summary>
        private const float Shut = Closes + 2.1f, AtOther = Shut + 2.6f, Wide = 96f, HalfOpen = 55f;
        private const float Walk = 1.45f, Run = 3.6f;

        [SerializeField] private VillagerBody ren, master;
        [SerializeField] private VillagerBody[] five;
        [SerializeField, Tooltip("Where each of the five stands in the yard.")] private Transform[] round;
        [SerializeField] private Transform leftLeaf, rightLeaf, bar, sword;
        [SerializeField] private Transform[] blades;
        [SerializeField] private ParticleSystem snow;
        [SerializeField] private AudioClip gate, shout;
        [SerializeField] private AudioClip[] clashes;
        [SerializeField] private Color moon = new Color(.62f, .72f, 1f), air = new Color(.050f, .065f, .105f);

        private Transform _root;
        private VillagerBody.Embrace _embrace;
        private CharacterMotor _ren;
        private CharacterMotor[] _five;
        private float _time, _bend;
        private int _round;
        private Vector3 _swordAt;
        private Quaternion _swordWay;

        /// <summary>Somebody says something: who, and what.</summary>
        public Action<string, string> Says { get; set; }

        private void Awake()
        {
            _root = transform;
            _ren = ren.GetComponent<CharacterMotor>();
            _five = Array.ConvertAll(five, f => f.GetComponent<CharacterMotor>());
            (_swordAt, _swordWay, _embrace) = (sword.position, sword.rotation, new VillagerBody.Embrace(sword));
            (master.Activity, master.Down) = (Core.Activity.Sleep, 1f);
            Fallen(false);
            foreach (Transform blade in blades) blade.gameObject.SetActive(false);
        }

        /// <summary>Whoever looks into the yard before Ren has turned round sees nobody lying there: it has not happened yet.</summary>
        private void Fallen(bool shown)
        {
            foreach (Renderer part in master.GetComponentsInChildren<Renderer>(true)) part.enabled = shown;
            foreach (Renderer part in sword.GetComponentsInChildren<Renderer>(true)) part.enabled = shown;
        }

        private Vector3 At(float x, float z) => _root.TransformPoint(new Vector3(x, 0f, z));
        private Vector3 Way(float x, float z) => _root.TransformDirection(new Vector3(x, 0f, z));
        private static float Rises(float t, float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

        // ------------------------------------------------ the course
        /// <param name="skips">Asked every frame: enough of it.</param>
        /// <param name="ends">Called shortly before the end: the screen may grow dark.</param>
        public IEnumerator Play(CameraRig rig, Func<bool> skips, Action ends)
        {
            Camera view = Camera.main;
            using var night = new Night(view, FindFirstObjectByType<RegionStreamer>() != null ? RenderSettings.sun : null, moon, air);
            rig.Director = Film;
            bool order = false, opened = false, fallen = false, called = false, shouted = false, over = false;
            int blow = 0;
            float[] blows = { Hears + .4f, Hears + 1.0f, Hears + 2.0f, Hears + 2.5f, Hears + 3.8f };
            for (_time = 0f; _time < End && !skips(); _time += GameTime.Step)
            {
                float t = _time, dt = GameTime.Step;
                if (t > 1.2f && !order) { order = true; Says?.Invoke("???", Core.BlackClothWords.OpenTheGate); }
                if (t > Opens - .2f && !opened) { opened = true; AudioSource.PlayClipAtPoint(gate, view.transform.position, .8f); }
                if (t > Runs - 1f && !fallen) { fallen = true; Fallen(true); }
                if (blow < blows.Length && t > blows[blow]) { AudioSource.PlayClipAtPoint(clashes[blow % clashes.Length], view.transform.position + view.transform.forward * 3f, blow == blows.Length - 1 ? .22f : .13f); blow++; }
                if (t > Runs + 1.2f && !called) { called = true; Says?.Invoke("Ren", Core.BlackClothWords.Master); }
                if (t > Flees - .3f && !shouted) { shouted = true; Says?.Invoke("???", Core.BlackClothWords.LeaveTheSword); }
                if (t > End - 1.1f && !over) { over = true; ends(); }
                night.Shine(t < Opens ? 32f : t < Hears ? 214f : t < Runs ? 12f : t < Sees ? 300f : _root.InverseTransformPoint(ren.transform.position).z > .1f ? 188f : 214f);
                Doors(t);
                Boy(t, dt);
                TheFive(t);
                yield return null;
            }
            if (!over) ends();
            for (float t = 0f; t < 1.0f; t += GameTime.Step) { _time += GameTime.Step; Boy(_time, GameTime.Step); yield return null; }
            rig.Director = null;
        }

        private void Doors(float t)
        {
            float open = Rises(t, Opens + .3f, Opens + 3.0f);
            leftLeaf.localRotation = Quaternion.Euler(0f, Mathf.Lerp(Wide, HalfOpen, Rises(t, AtOther, Hears + .5f)) * open, 0f);
            rightLeaf.localRotation = Quaternion.Euler(0f, -RightOpen(t) * open, 0f);
        }

        private static float RightOpen(float t) => Wide * (1f - Rises(t, Closes, Shut));

        /// <summary>Where he stands who pushes a leaf shut, behind its free end, and where he looks.</summary>
        /// <param name="side">1 the right leaf, -1 the left one.</param>
        private (Vector3 at, Vector3 looks) Behind(float side, float open)
        {
            float a = open * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            return (At(side * (1.44f - c + .50f * s), -s - .50f * c), Way(-side * s, c));
        }

        private void Boy(float t, float dt)
        {
            Posture? does = null;
            float given = 0f;
            Vector3 goal = At(-.10f, -.62f), looks = Way(0f, 1f);
            float pace = Walk;
            if (t < Opens)
            {
                // To the gate, both hands under the bar, up and off.
                float takes = Rises(t, 2.6f, 3.5f);
                (does, given) = (Posture.LiftsABar(Rises(t, 3.7f, 5.2f)), takes);
            }
            else if (t < Closes - 1.5f) (goal, looks) = (At(2.05f, -2.7f), Way(-1f, .25f)); // aside, beside the open leaf
            else if (t < Shut)
            {
                (goal, looks) = Behind(1f, RightOpen(t));
                (does, given) = (Posture.Pushing, Rises(t, Closes - .5f, Closes));
            }
            else if (t < AtOther - .15f)
            {
                // Round the end of the other leaf.
                Vector3 now = _root.InverseTransformPoint(ren.transform.position);
                goal = now.x > -1.5f && now.z > -2.2f && _round == 0 ? At(-1.5f, -2.0f) : _round < 2 ? At(-2.3f, -1.75f) : Behind(-1f, Wide).at;
                looks = _round < 2 ? Vector3.zero : Behind(-1f, Wide).looks;
                pace = Walk + .5f;
                if (_round < 2 && Vector3.ProjectOnPlane(goal - ren.transform.position, Vector3.up).magnitude < .25f) _round++;
                (does, given) = (Posture.Pushing, 1f - Rises(t, Shut, Shut + .35f));
            }
            else if (t < Runs)
            {
                // The other leaf is on its way when he hears it. He stops, and turns round.
                (goal, looks) = Behind(-1f, Mathf.Lerp(Wide, HalfOpen, Rises(t, AtOther, Hears + .5f)));
                (does, given) = (Posture.Pushing, Rises(t, AtOther - .15f, AtOther + .25f) * (1f - Rises(t, Hears + .9f, Hears + 1.6f)));
                if (t > Hears + 1.3f) looks = Way(.30f, -1f);
            }
            else if (t < Takes)
            {
                bool there = t > Sees;
                goal = there ? At(-.7f, -10.3f) : At(.6f, -9.0f);
                pace = there ? .9f : Run;
                looks = there ? master.transform.position - ren.transform.position : Vector3.zero;
            }
            else if (t < Flees)
            {
                // Down to it, the fist closes round the handle where it lies; it comes up with him, the other hand takes it too, and he holds it to his chest.
                (goal, looks) = StandsAt;
                _bend = t > Takes + .7f ? Mathf.MoveTowards(_bend, 1f, dt / 3.9f) : 0f;
                (does, given) = (Posture.PickingUp(_bend), Core.Picking.Weight(_bend));
                ren.Embraces = _bend > 0f ? _embrace : null;
                _embrace.Right = Rises(_bend, Core.Picking.Down * .55f, Core.Picking.Has - .05f);
                _embrace.Lifted = Rises(_bend, Core.Picking.Has, Core.Picking.Up + .04f);
                _embrace.Left = Rises(_bend, Core.Picking.Has + .10f, Core.Picking.Up);
            }
            else
            {
                // Out where the gate stands open still.
                float z = _root.InverseTransformPoint(ren.transform.position).z;
                (goal, looks, pace) = (z < -1.3f ? At(-.12f, -.75f) : z < .2f ? At(-.50f, .9f) : At(-.1f, 14f), Vector3.zero, Run + .4f);
                (_embrace.Right, _embrace.Left, _embrace.Lifted) = (1f, 1f, 1f);
            }
            Go(_ren, goal, looks, pace);
            (ren.Does, ren.Given, ren.Walks) = (does, given, t > Opens && t < Runs);
            ren.LooksAt = t > Sees - 1f && t < Takes ? master.transform : null;
            bar.gameObject.SetActive(t < Opens);
            if (t >= 3.5f && t < Opens) bar.position = At(0f, -.15f) + Vector3.up * (1.28f + .24f * Rises(t, 3.7f, 5.2f)) - Way(0f, 1f) * (.10f * Rises(t, 4.6f, 5.4f));
        }

        /// <summary>Where he goes down for the sword so that the handle lies before his right hand, and where he looks.</summary>
        private (Vector3 at, Vector3 looks) StandsAt
        {
            get
            {
                Vector3 to = Vector3.ProjectOnPlane(_embrace.Grip - At(-.7f, -10.3f), Vector3.up).normalized, right = Vector3.Cross(Vector3.up, to), at = _embrace.Grip - (to * .50f + right * .12f) * ren.transform.lossyScale.y;
                return (new Vector3(at.x, _root.position.y, at.z), to);
            }
        }

        private void TheFive(float t)
        {
            bool inside = t > Runs - 1f;
            for (int i = 0; i < five.Length; i++)
            {
                if (inside && !blades[i].gameObject.activeSelf)
                {
                    blades[i].gameObject.SetActive(true);
                    _five[i].Teleport(round[i].position, round[i].rotation);
                }
                if (inside)
                {
                    five[i].LooksAt = t > Takes + 2.2f + i * .23f ? ren.transform : null;
                    // The first two take a step after him, and stay.
                    Vector3 goal = t > Flees && i < 2 ? round[i].position + (ren.transform.position - round[i].position).normalized * 1.1f : round[i].position;
                    Go(_five[i], goal, t > Flees - .5f ? ren.transform.position - five[i].transform.position : round[i].forward, .9f);
                    continue;
                }
                // One after the other out of the dark, through the gate, and on without a look.
                float side = i % 2 == 0 ? -.42f : .40f, starts = Opens + 1.5f + i * .4f;
                if (t < starts) { _five[i].Move(Vector3.zero); continue; }
                Vector3 to = five[i].transform.position.z - _root.position.z > .5f ? At(side * .8f, 0f) : At(side * 2.5f, -16f);
                Go(_five[i], to, Vector3.zero, Walk + .06f * (i % 3));
            }
        }

        private static void Go(CharacterMotor who, Vector3 goal, Vector3 looks, float pace)
        {
            Vector3 to = Vector3.ProjectOnPlane(goal - who.transform.position, Vector3.up);
            bool there = to.magnitude < .06f;
            who.Move(there ? Vector3.zero : Vector3.ClampMagnitude(to * 3f, pace));
            who.Face(!there && to.magnitude > .35f ? to : looks);
        }

        // ------------------------------------------------ the camera
        private void Film(Camera view)
        {
            float t = _time;
            Vector3 eye, at;
            float angle;
            Vector3 boy = ren.transform.position, dead = master.transform.position;
            if (t < Opens)
            {
                // Behind him, before the closed gate; then nearer, to his hands.
                float k = Rises(t, 1.6f, 5.4f);
                at = Vector3.Lerp(At(-.05f, 0f) + Vector3.up * 1.55f, At(0f, 0f) + Vector3.up * 1.32f, k);
                eye = Vector3.Lerp(At(1.9f, -5.4f) + Vector3.up * 1.05f, At(1.35f, -2.25f) + Vector3.up * 1.45f, k);
                angle = 42f;
            }
            else if (t < Hears)
            {
                // Outside, low in the snow: the gate opens, and they pass on both sides. Then he shuts it, and they are only shadows behind him.
                float k = Rises(t, Opens, Closes), near = Rises(t, Closes - .8f, Hears);
                at = Vector3.Lerp(At(.1f, -2f) + Vector3.up * 1.25f, At(-.15f, -4f) + Vector3.up * 1.2f, k);
                eye = Vector3.Lerp(Vector3.Lerp(At(-.15f, 5.4f) + Vector3.up * .55f, At(-.05f, 3.9f) + Vector3.up * .75f, k), At(-.35f, 3.5f) + Vector3.up * 1.05f, near);
                angle = 40f;
            }
            else if (t < Runs)
            {
                // From the yard, near: he has his back to us, hears it, and turns round. What happens, happens behind us.
                float k = Rises(t, Hears, Runs);
                Vector3 head = boy + Vector3.up * 1.40f;
                float hands = 1f - Rises(t, Hears + 1.2f, Hears + 2.4f); // first what they do, then the face
                at = head + Vector3.down * (.05f + .20f * hands) + Way(0f, .22f) * hands;
                eye = head + Way(.42f + .75f * hands, -1f + .35f * hands).normalized * (Mathf.Lerp(1.35f, .95f, k) + .35f * hands) + Vector3.up * .02f;
                angle = 34f;
            }
            else if (t < Sees)
            {
                // With him, from the side, as he runs.
                at = boy + Vector3.up * 1.12f + Way(0f, -1f) * .5f;
                eye = boy + Way(2.5f, -1.3f) + Vector3.up * .95f;
                angle = 46f;
            }
            else if (t < Lies)
            {
                // Over his shoulder: the five, and who lies between them.
                float k = Rises(t, Sees, Lies);
                at = dead + Vector3.up * Mathf.Lerp(.95f, .75f, k);
                eye = Vector3.Lerp(At(1.7f, -7.0f) + Vector3.up * 1.75f, At(1.5f, -8.0f) + Vector3.up * 1.6f, k);
                angle = 44f;
            }
            else if (t < Takes)
            {
                // The face of an old man asleep, and then the sword beside him.
                float k = Rises(t, Lies + 1.7f, Takes - .4f);
                Vector3 head = master.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head).position, side = Vector3.ProjectOnPlane(_swordAt - head, Vector3.up).normalized;
                at = Vector3.Lerp(head + Vector3.up * .06f, _swordAt + _swordWay * Vector3.forward * .25f, k);
                eye = Vector3.Lerp(head + side * .62f + Vector3.up * .42f, _swordAt + side * .55f + Vector3.up * .62f, k);
                angle = 38f;
            }
            else if (t < Flees)
            {
                float k = Rises(t, Takes, Flees);
                at = Vector3.Lerp(_swordAt + Vector3.up * .55f, boy + Vector3.up * 1.05f, k);
                eye = _swordAt + Way(2.4f, 1.0f) + Vector3.up * Mathf.Lerp(.55f, .8f, k);
                angle = 44f;
            }
            else if (_root.InverseTransformPoint(boy).z > .1f)
            {
                // Before him, as he runs into the woods with the sword in his arms.
                at = boy + Vector3.up * 1.10f;
                eye = boy + Way(.95f, 2.1f) + Vector3.up * 1.20f;
                angle = 40f;
            }
            else
            {
                // From outside again: he comes through the gate, and behind him they stand.
                at = Vector3.Lerp(At(0f, -7f), boy, .35f) + Vector3.up * 1.15f;
                eye = At(-1.15f, 4.3f) + Vector3.up * .9f;
                angle = 38f;
            }
            view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
            view.fieldOfView = angle;
            snow.transform.position = eye + view.transform.forward * 5f + Vector3.up * 3.5f;
        }

        /// <summary>The light of that night, as long as it lasts; then everything is as it was.</summary>
        private sealed class Night : IDisposable
        {
            private readonly Camera _view;
            private readonly Light _sun;
            private readonly (Quaternion way, Color colour, float strong) _was;
            private readonly (Color sky, Color middle, Color ground, Color fog, float dense, float shine) _air;
            private readonly CameraClearFlags _clears;
            private readonly Color _behind;
            private readonly GameObject[] _leaves;

            public Night(Camera view, Light sun, Color moon, Color air)
            {
                (_view, _sun, _clears, _behind) = (view, sun, view.clearFlags, view.backgroundColor);
                _air = (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor, RenderSettings.fogColor, RenderSettings.fogDensity, RenderSettings.reflectionIntensity);
                if (sun != null)
                {
                    _was = (sun.transform.rotation, sun.color, sun.intensity);
                    sun.transform.rotation = Quaternion.Euler(36f, 214f, 0f);
                    (sun.color, sun.intensity) = (moon, .85f);
                }
                RenderSettings.ambientSkyColor = new Color(.32f, .39f, .58f);
                RenderSettings.ambientEquatorColor = new Color(.23f, .28f, .41f);
                RenderSettings.ambientGroundColor = new Color(.21f, .25f, .35f);
                (RenderSettings.fogColor, RenderSettings.fogDensity, RenderSettings.reflectionIntensity) = (air, .030f, .15f);
                (view.clearFlags, view.backgroundColor) = (CameraClearFlags.SolidColor, air);
                _leaves = Array.ConvertAll(view.GetComponentsInChildren<ParticleSystem>(), p => p.gameObject);
                foreach (GameObject leaves in _leaves) leaves.SetActive(false);
            }

            /// <summary>Every shot has its moon, as in a film: it stands where it lights whom we look at.</summary>
            public void Shine(float to) { if (_sun != null) _sun.transform.rotation = Quaternion.Euler(36f, to, 0f); }

            public void Dispose()
            {
                if (_sun != null) { _sun.transform.rotation = _was.way; (_sun.color, _sun.intensity) = (_was.colour, _was.strong); }
                (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = (_air.sky, _air.middle, _air.ground);
                (RenderSettings.fogColor, RenderSettings.fogDensity, RenderSettings.reflectionIntensity) = (_air.fog, _air.dense, _air.shine);
                if (_view != null) (_view.clearFlags, _view.backgroundColor) = (_clears, _behind);
                foreach (GameObject leaves in _leaves) if (leaves != null) leaves.SetActive(true);
            }
        }
    }
}
