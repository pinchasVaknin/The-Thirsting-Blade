using System;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>Lets Ren open every <see cref="Coffer"/> in the world, once, with his own hands: lid and thing go where his hands are. The course is <see cref="ChestOpening"/>, the body <see cref="Posture.OpeningAChest"/>.</summary>
    [DefaultExecutionOrder(120)] // after the body, before the camera
    public sealed class Chests : MonoBehaviour
    {
        /// <summary>How far before its edge he kneels; how near he must be, and how much higher or lower it may stand than he.</summary>
        public const float Before = .30f;
        private const float Near = 1.7f, Level = 1f;

        [SerializeField] private PlayerController player;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private Hud hud;

        private readonly ChestOpening _lifts = new ChestOpening();
        private Combatant _self;
        private Transform _hand;
        private float _size, _looks;
        private Func<Hoard, bool> _free;
        private Coffer _near, _opens;

        /// <summary>From now on they can be opened.</summary>
        /// <param name="free">False as long as somebody watches over it.</param>
        public void Open(Func<Hoard, bool> free)
        {
            if (_free != null) return;
            _free = free;
            talk.AsideTaken += Take;
        }

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            var body = player.GetComponentInChildren<Animator>();
            (_hand, _size) = (body.GetBoneTransform(HumanBodyBones.RightHand), body.transform.lossyScale.y);
            _lifts.Moves += () => _opens.Creaks();
            _lifts.Taken += () => Savings.InHand(_opens.Inside, _hand, player.transform);
            _lifts.PutAway += () =>
            {
                if (_opens.Holds.GoesInto(player.Pack)) hud.Found(System.Array.ConvertAll(_opens.Holds.Finds, f => f.In(player.Pack)));
                _opens.IsEmpty();
            };
        }

        private void Start() { if (TollGate.ByItself || BanditCamp.ByItself || ChestWatch.Runs) Open(_ => true); }

        private void Update()
        {
            if (_free == null || !player.isActiveAndEnabled || GameTime.Paused) return;
            if ((_looks -= Time.deltaTime) <= 0f) { _looks = .25f; Look(); }
            bool free = _near != null && !_near.Emptied && !talk.Busy && !player.Works && !player.PicksUp && !player.Labours && !player.Rides && !player.Sits && _self.Target == null && !_self.Fighter.IsDead;
            talk.OfferAside(this, free ? _near.Holds.Offer : "");
        }

        private void Look()
        {
            _near = null;
            float best = Near;
            for (int i = 0; i < Coffer.All.Count; i++)
            {
                Coffer one = Coffer.All[i];
                if (one.Emptied) continue;
                if (player.Pack.HasEmptied(one.Holds.Place)) { if (one != _opens || !_lifts.Going) one.IsEmpty(); continue; }
                Vector3 to = one.transform.position - player.transform.position;
                float away = new Vector2(to.x, to.z).magnitude;
                if (away >= best || Mathf.Abs(to.y) > Level || !_free(one.Holds)) continue;
                // Not through a wall.
                if (Physics.Linecast(one.transform.position + Vector3.up * .55f, player.transform.position + Vector3.up * 1.1f, Layers.Scenery, QueryTriggerInteraction.Ignore)) continue;
                (best, _near) = (away, one);
            }
        }

        private void Take()
        {
            if (!talk.IsAsideOf(this) || _near == null) return;
            Transform chest = _near.transform;
            Coffer was = _opens;
            _opens = _near;
            if (!player.Work(_lifts, chest.position + chest.forward * (_near.Front + Before), -chest.forward, Pose, () => ChestOpening.Weight(_lifts.Progress))) _opens = was;
        }

        private Vector3 Seen(Vector3 point) => Quaternion.Inverse(player.transform.rotation) * (point - player.transform.position) / _size;

        private Posture Pose()
        {
            if (!_opens.Emptied) _opens.Turn(ChestOpening.Lid(_lifts.Progress));
            return Posture.OpeningAChest(_lifts.Progress, Seen(_opens.Edge), _opens.Half * .6f / _size, _lies);
        }

        private Vector3 _lies;

        private void LateUpdate()
        {
            // Where the thing lies, as long as it lies there.
            if (_lifts.Going && _lifts.Progress < ChestOpening.In && _opens.Inside != null) _lies = Seen(_opens.Inside.position);
        }
    }
}
