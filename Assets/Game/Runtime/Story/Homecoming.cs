using System;
using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// What the Vale learns of Daikichi (<see cref="Mender"/>). Sent home he sits at the hearth of his father, and the three of them speak of it. Killed, Ren comes back with the sandal: Gohei sees it, lays down his hoe, asks,
    /// takes the hoe up again and turns his back. From then on neither he nor the boy has a word or a look for Ren.
    /// </summary>
    [DefaultExecutionOrder(120)] // the hoe after the hands
    public sealed class Homecoming : MonoBehaviour
    {
        /// <summary>Metres: from here on Gohei is in the field with his hoe; he sees what Ren carries.</summary>
        private const float Expects = 95f, Sees = 5.2f;
        private const float Lays = 1.7f, Takes = 1.6f, Stands = 1.0f;

        [SerializeField] private PlayerController player;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private SandalMeeting meeting;
        [SerializeField] private GameObject hoe;

        private Func<string, bool> _hasTalked;
        private Action _keeps;
        private VillagerMind _gohei, _sota, _he;
        private VillagerBody _body;
        private Transform _hoe;
        private Combatant _self;
        private bool _open, _home, _hoes, _scene, _shunned;
        private float _look, _time, _low, _held = 1f;
        private Vector3 _lies;
        private Quaternion _liesWay;

        public VillagerMind Gohei => _gohei;
        public VillagerMind Daikichi => _he;
        public Transform Hoe => _hoe;
        /// <summary>Gohei is hearing it now.</summary>
        public bool Tells => _scene;
        public bool IsHome => _home;

        private void Awake() => _self = player.GetComponent<Combatant>();

        /// <param name="hasTalked">Has Ren spoken with this one since the morning?</param>
        /// <param name="keeps">Something is to be remembered.</param>
        public void Open(Func<string, bool> hasTalked, Action keeps)
        {
            (_open, _hasTalked, _keeps) = (true, hasTalked, keeps);
            foreach (VillagerMind who in FindObjectsByType<VillagerMind>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (who.Name == MenderWords.Gohei) _gohei = who;
                else if (who.Name == MenderWords.Sota) _sota = who;
                else if (who.Name == MenderWords.Daikichi) _he = who;
            _body = _gohei.GetComponent<VillagerBody>();
        }

        private void Update()
        {
            if (!_open || meeting.Mender == null || GameTime.Paused || !player.isActiveAndEnabled) return;
            if (_hoes) Hoeing();
            if ((_look += Time.deltaTime) < .25f) return;
            _look = 0f;
            Mender he = meeting.Mender;
            if (!_home && he.Stage == MenderStage.Home && meeting.IsGone) ComesHome();
            if (he.Stage != MenderStage.Dead || !he.SandalTaken) return;
            float far = Vector3.Distance(player.transform.position, _gohei.transform.position);
            if (!_hoes && far < Expects && !talk.Busy) TakesHoe(he.Told);
            if (he.Told) { if (!_scene) Shuns(); return; }
            if (_hoes && !_scene && far < Sees && _gohei.IsThere && !talk.Busy && !player.Rides && _self.Target == null && !player.Labours && !player.Works && !player.PicksUp && !player.Sits) StartCoroutine(Hears());
        }

        // ------------------------------------------------ he is back
        private void ComesHome()
        {
            if (!StoryDirector.Unseen(_he.transform.position + Vector3.up) || !StoryDirector.Unseen(_he.transform.position + Vector3.up * 1.7f)) return;
            _home = true;
            _he.gameObject.SetActive(true);
            _he.Send("table", true);
            (_he.Talk, _he.Remark) = (null, MenderWords.AtHome(MenderWords.Daikichi));
            (_sota.Talk, _sota.Remark) = (null, MenderWords.AtHome(MenderWords.Sota));
            _sota.LetGo();
            _gohei.Remark = "";
            _gohei.Talk = _hasTalked(MenderWords.Gohei) ? null : MenderWords.CameBack();
        }

        // ------------------------------------------------ he will not come back
        /// <summary>He is in the field before Ren comes in sight of it, and works.</summary>
        private void TakesHoe(bool told)
        {
            if (!StoryDirector.Unseen(_gohei.transform.position + Vector3.up * 1.2f)) return;
            _hoes = true;
            _gohei.Send("furrow", true);
            _gohei.Remark = "";
            _gohei.Talk = null;
            _hoe = Instantiate(hoe).transform;
            (_low, _held) = (0f, 1f);
            if (told) _gohei.Faces = null;
        }

        private void Hoeing()
        {
            if (_scene) return;
            _time += Time.deltaTime;
            _body.Does = Posture.Hoeing(_time);
            _body.Given = 1f;
        }

        private IEnumerator Hears()
        {
            _scene = true;
            // The stroke he has begun he brings to its end.
            float stroke = Posture.HoeStroke;
            for (float end = Mathf.Ceil(_time / stroke) * stroke; _time < end;) { Step(); yield return null; }
            _time = 0f;
            for (_low = 0f; _low < 1f; _low = Mathf.MoveTowards(_low, 1f, Time.deltaTime / Lays)) { Lays_(1f); yield return null; }
            _low = 1f;
            LetsGo();
            for (float given = 1f; given > 0f; given = Mathf.MoveTowards(given, 0f, Time.deltaTime / Stands)) { Lays_(Mathf.SmoothStep(0f, 1f, given)); yield return null; }
            (_body.Does, _body.Given) = (null, 0f);

            bool over = false;
            _gohei.Held = true;
            talk.Play(MenderWords.GoheiHears(), _gohei.transform, () => over = true);
            while (!over) { _body.Does = null; yield return null; }
            meeting.Tells();
            _keeps?.Invoke();

            // Down to the hoe, and round with it.
            _gohei.Shuns = true;
            Vector3 away = Vector3.ProjectOnPlane(_gohei.transform.position - player.transform.position, Vector3.up).normalized;
            for (float given = 0f; given < 1f; given = Mathf.MoveTowards(given, 1f, Time.deltaTime / Stands))
            {
                _gohei.Faces = _liesWay * Vector3.forward;
                Lays_(Mathf.SmoothStep(0f, 1f, given));
                yield return null;
            }
            _held = 0f;
            for (; _low > 0f; _low = Mathf.MoveTowards(_low, 0f, Time.deltaTime / Takes)) { _held = Mathf.MoveTowards(_held, 1f, Time.deltaTime * 4f); Lays_(1f); yield return null; }
            (_low, _held) = (0f, 1f);
            _gohei.Faces = away;
            for (float t = 0f; t < 1.1f; t += Time.deltaTime) { Lays_(1f); yield return null; }
            _gohei.Held = false;
            Shuns();
            _scene = false;

            void Step() { _time += Time.deltaTime; _body.Does = Posture.Hoeing(_time); _body.Given = 1f; }
            void Lays_(float given) { _body.Does = Posture.LayingTheHoe(_low); _body.Given = given; }
        }

        /// <summary>The hoe stays where his hands have brought it.</summary>
        private void LetsGo()
        {
            Transform he = _gohei.transform;
            _held = 0f;
            _lies = _hoe.position;
            _liesWay = he.rotation;
            _lying = Quaternion.LookRotation(Vector3.ProjectOnPlane(_hoe.forward, Vector3.up), _hoe.up);
            _lies.y = TollGate.Earth(_lies).y + .16f; // the blade stands in the furrow, the handle lies on the leaves
        }
        private Quaternion _lying;

        /// <summary>Neither he nor the boy: no word, no look. The boy goes back to his games and leaves Ren alone.</summary>
        private void Shuns()
        {
            if (_shunned) return;
            _shunned = true;
            foreach (VillagerMind who in new[] { _gohei, _sota }) { who.Shuns = true; who.Talk = null; who.Remark = ""; }
        }

        private void LateUpdate()
        {
            if (_hoe == null || GameTime.Paused) return;
            Vector3 upper = _body.PalmOf(1), lower = _body.PalmOf(0), along = lower - upper;
            if (along.sqrMagnitude < .0001f) return;
            Quaternion way = Quaternion.LookRotation(along, _gohei.transform.up);
            if (_held >= 1f) { _hoe.SetPositionAndRotation(lower, way); return; }
            _hoe.SetPositionAndRotation(Vector3.Lerp(_lies, lower, _held), Quaternion.Slerp(_lying, way, _held));
        }
    }
}
