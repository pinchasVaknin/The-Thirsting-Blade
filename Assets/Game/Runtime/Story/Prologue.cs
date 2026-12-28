using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Game
{
    /// <summary>
    /// The night at the gate, before the game: Ren, fourteen, opens the gate for five covered people, hears steel, and comes for the end. A scene of its own, loaded far away from the
    /// valley, filmed from here and thrown away. It shows only what Ren saw; nothing in it may tell more (Docs/Story.md).
    /// </summary>
    public sealed class Prologue : MonoBehaviour
    {
        public const string SceneName = "Prologue";

        /// <summary>When each shot begins, seconds, and the end.</summary>
        private const float Opens = 6.2f, Waits = 16.5f, Runs = 24.0f, Sees = 26.9f, Lies = 32.6f, Takes = 37.6f, Flees = 43.4f, End = 48.0f;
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

        private Transform _root, _hand;
        private CharacterMotor _ren;
        private CharacterMotor[] _five;
        private float _time, _bend, _inFist;
        private Vector3 _swordAt;
        private Quaternion _swordWay;
        private bool _filming;

        /// <summary>Somebody says something: who, and what.</summary>
        public Action<string, string> Says { get; set; }

        private void Awake()
        {
            _root = transform;
            _ren = ren.GetComponent<CharacterMotor>();
            _five = Array.ConvertAll(five, f => f.GetComponent<CharacterMotor>());
            _hand = ren.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
            (_swordAt, _swordWay) = (sword.position, sword.rotation);
            (master.Activity, master.Down) = (Core.Activity.Sleep, 1f);
            foreach (Transform blade in blades) blade.gameObject.SetActive(false);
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
            _filming = true;
            bool order = false, opened = false, called = false, shouted = false, over = false;
            int blow = 0;
            float[] blows = { Waits + 2.6f, Waits + 3.3f, Waits + 4.4f, Waits + 4.9f, Waits + 6.2f };
            for (_time = 0f; _time < End && !skips(); _time += GameTime.Step)
            {
                float t = _time, dt = GameTime.Step;
                if (t > 1.2f && !order) { order = true; Says?.Invoke("???", Core.BlackClothWords.OpenTheGate); }
                if (t > Opens - .2f && !opened) { opened = true; AudioSource.PlayClipAtPoint(gate, view.transform.position, .8f); }
                if (blow < blows.Length && t > blows[blow]) { AudioSource.PlayClipAtPoint(clashes[blow % clashes.Length], view.transform.position + view.transform.forward * 3f, blow == blows.Length - 1 ? .22f : .13f); blow++; }
                if (t > Runs + 1.2f && !called) { called = true; Says?.Invoke("Ren", Core.BlackClothWords.Master); }
                if (t > Flees - .3f && !shouted) { shouted = true; Says?.Invoke("???", Core.BlackClothWords.LeaveTheSword); }
                if (t > End - 1.1f && !over) { over = true; ends(); }
                night.Shine(t < Opens ? 32f : t >= Waits && t < Sees ? 60f : 214f);
                Doors(t);
                Boy(t, dt);
                TheFive(t);
                yield return null;
            }
            if (!over) ends();
            for (float t = 0f; t < 1.0f; t += GameTime.Step) { _time += GameTime.Step; Boy(_time, GameTime.Step); yield return null; }
            _filming = false;
            rig.Director = null;
        }

        private void Doors(float t)
        {
            float open = Rises(t, Opens + .3f, Opens + 3.0f);
            leftLeaf.localRotation = Quaternion.Euler(0f, 96f * open, 0f);
            rightLeaf.localRotation = Quaternion.Euler(0f, -96f * open, 0f);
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
            else if (t < Waits) (goal, looks) = (At(2.05f, -2.7f), Way(-1f, .25f)); // aside, beside the open leaf
            else if (t < Runs) { goal = At(2.05f, -2.7f); looks = t < Waits + 3f ? Way(-1f, .25f) : Way(-.25f, -1f); }
            else if (t < Takes)
            {
                bool there = t > Sees;
                goal = there ? At(-.7f, -10.3f) : At(.6f, -9.0f);
                pace = there ? .9f : Run;
                looks = there ? master.transform.position - ren.transform.position : Vector3.zero;
            }
            else if (t < Flees)
            {
                goal = StandsAt;
                looks = Vector3.ProjectOnPlane(_swordAt - ren.transform.position, Vector3.up);
                _bend = Mathf.MoveTowards(_bend, 1f, dt / 3.1f);
                float p = Mathf.Lerp(0f, Core.Picking.Up + .04f, _bend);
                if (t > Takes + .7f) (does, given) = (Posture.PickingUp(p), Core.Picking.Weight(p));
                else _bend = 0f;
                _inFist = Rises(p, Core.Picking.Has - .02f, Core.Picking.Has + .02f);
            }
            else (goal, looks, pace, _inFist) = (At(.2f, 14f), Vector3.zero, Run + .4f, 1f);
            Go(_ren, goal, looks, pace);
            (ren.Does, ren.Given) = (does, given);
            ren.LooksAt = t > Sees - 1f && t < Takes ? master.transform : null;
            bar.gameObject.SetActive(t < Opens);
            if (t >= 3.5f && t < Opens) bar.position = At(0f, -.15f) + Vector3.up * (1.28f + .24f * Rises(t, 3.7f, 5.2f)) - Way(0f, 1f) * (.10f * Rises(t, 4.6f, 5.4f));
        }

        private Vector3 StandsAt => Vector3.ProjectOnPlane(_swordAt, Vector3.up) + Vector3.up * _root.position.y + (Vector3.ProjectOnPlane(At(-.7f, -10.3f) - _swordAt, Vector3.up)).normalized * .42f;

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

        private void LateUpdate()
        {
            if (!_filming || _inFist <= 0f) return;
            // The sword goes with his fist: by the scabbard's place of the handle, the blade down and behind him.
            Transform body = ren.transform;
            Vector3 fist = _hand.position + body.forward * .04f + Vector3.down * .04f;
            Quaternion way = Quaternion.LookRotation(Quaternion.AngleAxis(24f, body.right) * (body.right * .28f + body.forward) , Vector3.up);
            Quaternion now = Quaternion.Slerp(_swordWay, way, _inFist);
            sword.SetPositionAndRotation(Vector3.Lerp(_swordAt, fist + now * Vector3.forward * .11f, _inFist), now);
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
            else if (t < Waits)
            {
                // Outside, low in the snow: the gate opens, and they pass on both sides.
                float k = Rises(t, Opens, Waits);
                at = Vector3.Lerp(At(.1f, -2f) + Vector3.up * 1.25f, At(.15f, -4f) + Vector3.up * 1.2f, k);
                eye = Vector3.Lerp(At(-.15f, 5.4f) + Vector3.up * .55f, At(-.05f, 3.9f) + Vector3.up * .75f, k);
                angle = 40f;
            }
            else if (t < Runs)
            {
                // His face. What happens, happens behind it.
                float k = Rises(t, Waits, Runs);
                Vector3 head = boy + Vector3.up * 1.40f;
                at = head + Vector3.down * .04f;
                eye = head + Way(-1f, .12f).normalized * Mathf.Lerp(1.15f, .9f, k) + Vector3.up * .02f;
                angle = 32f;
            }
            else if (t < Sees)
            {
                // With him, from the side, as he runs.
                at = boy + Vector3.up * 1.12f + Way(0f, -1f) * .5f;
                eye = boy + Way(-2.5f, -1.3f) + Vector3.up * .95f;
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
            else
            {
                // From outside again: he comes through the gate and past, and behind him they stand.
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
