using System;
using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// The first time the sword drinks, as a film of five shots: blood drips from the point; one drop stops and goes back up; the blood of the dead man comes through the air;
    /// the steel breaks open and drinks; Ren holds the blade up before his face, it beats like a heart, and his eyes are no longer only his own.
    /// </summary>
    public sealed class SwordWakes
    {
        /// <summary>When each shot begins, seconds, and the end of the last.</summary>
        private const float Drinks = 5.4f, Breaks = 9.6f, Looks = 14.6f, End = 19.6f;
        /// <summary>The steel does not open evenly: it holds, and gives way with a crack. When, and how far it is then, part of the way.</summary>
        private static readonly Vector2[] Gives = { new Vector2(.35f, .13f), new Vector2(.95f, .24f), new Vector2(1.25f, .40f), new Vector2(2.0f, .52f), new Vector2(2.25f, .71f), new Vector2(2.95f, 1f) };
        private const float FirstBeat = Looks + 1.9f, SecondBeat = Looks + 3.1f;

        [Serializable]
        public struct Sounds { public AudioClip Heartbeat, Breath, Rises, Breaks; }

        private readonly SwordAnimator _body;
        private readonly SwordMark _mark;
        private readonly SwordBlood _blood;
        private readonly AudioSource _inside;
        private readonly Sounds _sounds;
        private readonly Transform _dead, _head;
        private readonly float _crack, _ember;
        private float _time, _near;
        private Camera _view;
        private Vector3 _side, _apart;

        /// <summary>The blade has beaten once and his eyes change.</summary>
        public event Action EyesChange;
        public event Action Speaks;

        /// <param name="crack">How far the cracks come, a part of the blade.</param>
        /// <param name="ember">What is left of their light.</param>
        public SwordWakes(SwordAnimator body, SwordMark mark, SwordBlood blood, Transform dead, AudioSource inside, Sounds sounds, float crack, float ember)
        {
            (_body, _mark, _blood, _dead, _inside, _sounds, _crack, _ember) = (body, mark, blood, dead, inside, sounds, crack, ember);
            _head = body.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
        }

        private Vector3 Dead => _dead.position;

        /// <param name="skips">Asked every frame: enough of it.</param>
        public IEnumerator Play(CameraRig rig, Func<bool> skips)
        {
            _apart = Vector3.ProjectOnPlane(_blood.Point - Dead, Vector3.up).normalized;
            _side = Vector3.Cross(Vector3.up, _apart);
            // From the side where Ren does not stand.
            if (Vector3.Dot(_side, _body.transform.position - _blood.Point) > 0f) _side = -_side;
            rig.Director = Film;
            _blood.Haste = .42f;
            _blood.Rate = 1.05f;
            int given = 0;
            float opened = 0f, wasOpen = 0f, flash = 0f;
            bool rises = false, breath = false, first = false, second = false, speaks = false;
            for (_time = 0f; _time < End; _time += GameTime.Step)
            {
                if (skips()) break;
                float t = _time;
                // 1. It drips. The last drop does not fall.
                _mark.Flow += GameTime.Step * (t < 3.6f ? 16f : t < Drinks ? 0f : -150f * Mathf.InverseLerp(Drinks, Breaks, t));
                _blood.Holds = t > 2.7f;
                if (_blood.Holds && t < Drinks) _blood.Rate = 1.7f;
                _blood.DrawnUp = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.5f, 5.2f, t));
                if (t > 5.3f) _blood.Rate = 0f;
                _blood.Pool(Dead, .42f * Mathf.SmoothStep(0f, 1f, t / 3.5f) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Drinks + 1.6f, Breaks + 1.5f, t))));
                // 2. What fell and what the dead man has left comes to the point.
                if (t > 4.4f && !rises) { rises = true; _inside.PlayOneShot(_sounds.Rises, .8f * Saved.Sound); }
                _blood.Rises = Mathf.InverseLerp(Drinks - .2f, Drinks + 2.3f, t);
                _blood.Weave(Dead + Vector3.up * .06f, Mathf.InverseLerp(Drinks + .1f, Drinks + 2.6f, t), Mathf.InverseLerp(Breaks - .5f, Breaks + 2.4f, t));
                // 3. The steel gives way and drinks.
                if (t > Breaks - .3f && !breath) { breath = true; _inside.PlayOneShot(_sounds.Breath, .5f * Saved.Sound); }
                if (given < Gives.Length && t > Breaks + Gives[given].x)
                {
                    (wasOpen, opened, flash) = (_mark.Grown, Gives[given].y * _crack, 1f);
                    _inside.pitch = .92f + .05f * given;
                    _inside.PlayOneShot(_sounds.Breaks, (.45f + .10f * given) * Saved.Sound);
                    rig.Kick(.16f + .03f * given);
                    given++;
                }
                flash = Mathf.Max(0f, flash - GameTime.Step * 2.6f);
                _mark.Grown = Mathf.MoveTowards(_mark.Grown, opened, GameTime.Step * Mathf.Max(.05f, (opened - wasOpen) * 9f));
                _mark.Blood = Mathf.Lerp(.85f, 1f, Mathf.InverseLerp(Drinks + 1f, Breaks, t));
                _mark.Drunk = Mathf.InverseLerp(Breaks + .5f, Breaks + 4.4f, t);
                if (_mark.Drunk >= 1f) _mark.Blood = 0f;
                // 4. He looks at it, and it looks at him.
                _body.Beholds = t > Looks - .15f && t < End - .5f;
                float glow = .75f * Mathf.InverseLerp(Breaks + .4f, Breaks + 4f, t) * (1f - .6f * Mathf.InverseLerp(Breaks + 4.2f, FirstBeat - .3f, t)) * (1f - .8f * Mathf.InverseLerp(SecondBeat + .5f, End, t));
                _mark.Heat = glow + .55f * flash + 1.7f * Beat(t - FirstBeat) + 2.3f * Beat(t - SecondBeat);
                if (t > FirstBeat - .03f && !first) { first = true; _inside.pitch = 1f; _inside.PlayOneShot(_sounds.Heartbeat, .8f * Saved.Sound); }
                if (t > SecondBeat - .03f && !second) { second = true; _inside.PlayOneShot(_sounds.Heartbeat, Saved.Sound); EyesChange?.Invoke(); }
                if (t > SecondBeat + 1f && !speaks) { speaks = true; Speaks?.Invoke(); }
                yield return null;
            }
            if (!second) EyesChange?.Invoke();
            if (!speaks) Speaks?.Invoke();
            _inside.pitch = 1f;
            _body.Beholds = false;
            _blood.Clean();
            (_mark.Grown, _mark.Blood, _mark.Drunk, _mark.Flow, _mark.Heat) = (_crack, 0f, 0f, 0f, Mathf.Max(_ember, .15f));
            rig.Director = null;
            if (_view != null) _view.nearClipPlane = _near;
        }

        /// <summary>One beat of a heart: two blows.</summary>
        private static float Beat(float t) => Mathf.Exp(-Mathf.Pow((t - .07f) / .10f, 2f)) + .75f * Mathf.Exp(-Mathf.Pow((t - .34f) / .13f, 2f));

        // ------------------------------------------------ the camera
        private void Film(Camera view)
        {
            if (_view == null) (_view, _near) = (view, view.nearClipPlane);
            Transform sword = _body.Sword;
            Vector3 tip = _blood.Point, eye, at;
            float angle;
            if (_time < Drinks)
            {
                // Very near the point, the dead man behind it.
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.8f, 4.2f, _time));
                at = tip + Vector3.down * Mathf.Lerp(.165f, .012f, t);
                eye = at + (_apart * .75f + _side * .8f).normalized * Mathf.Lerp(.80f, .20f, t) + Vector3.up * Mathf.Lerp(.30f, .035f, t);
                angle = 34f;
            }
            else if (_time < Breaks)
            {
                // From the side: he on one end, the sword on the other.
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Drinks, Breaks, _time));
                at = Vector3.Lerp(Vector3.Lerp(Dead + Vector3.up * .12f, tip, .5f), tip, t);
                eye = at + (_side * 1f + _apart * Mathf.Lerp(.15f, .55f, t)).normalized * Mathf.Lerp(Mathf.Clamp((Dead - tip).magnitude * 1.05f, 1.4f, 2.6f), .55f, t) + Vector3.up * Mathf.Lerp(.42f, .12f, t);
                angle = 42f;
            }
            else if (_time < Looks)
            {
                // Along the steel from the point to the guard, to meet the cracks; then back to see all of it.
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Breaks, Breaks + 1.5f, _time)), back = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Breaks + 1.7f, Looks, _time));
                Vector3 flat = sword.right * (Vector3.Dot(sword.right, sword.position + sword.forward * .3f - _body.transform.position) < 0f ? -1f : 1f);
                at = sword.TransformPoint(new Vector3(0f, -.012f, Mathf.Lerp(Mathf.Lerp(.60f, .10f, t), .27f, back)));
                eye = at + (flat + Vector3.up * .40f + sword.forward * Mathf.Lerp(.55f, .15f, back)).normalized * Mathf.Lerp(Mathf.Lerp(.34f, .20f, t), .47f, back);
                angle = 38f;
            }
            else
            {
                // His face behind the blade.
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Looks, End, _time));
                Transform body = _body.transform;
                at = _head.position + Vector3.up * .03f + body.right * .03f;
                eye = _head.position + body.forward * Mathf.Lerp(1.15f, .74f, t) + body.right * Mathf.Lerp(.44f, .30f, t) - Vector3.up * .02f;
                angle = 34f;
            }
            if (Physics.Raycast(eye + Vector3.up * .8f, Vector3.down, out RaycastHit ground, 2f, Layers.Scenery, QueryTriggerInteraction.Ignore)) eye.y = Mathf.Max(eye.y, ground.point.y + .07f);
            view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
            view.fieldOfView = angle;
            view.nearClipPlane = .03f;
        }
    }
}
