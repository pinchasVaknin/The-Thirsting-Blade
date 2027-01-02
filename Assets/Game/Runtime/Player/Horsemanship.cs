using System;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>What there is between Ren and the horse: he bandages its bleeding leg, gets on and off it and whistles for it.</summary>
    [DefaultExecutionOrder(95)] // after the horse, before the body of whoever sits on it
    public sealed class Horsemanship : MonoBehaviour
    {
        private const float Reach = 1.75f, WhistleRests = 1.5f;

        [SerializeField] private PlayerController player;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private Hud hud;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private AudioClip whistle, winds;

        private readonly Bandaging _work = new Bandaging();
        private Combatant _self;
        private SwordAnimator _body;
        private Ride _ride;
        private float _sinceWhistle = 9f, _size;

        /// <summary>The story lets him see to the lame horse.</summary>
        public bool MayHeal { get; set; }
        /// <summary>The horse goes well again.</summary>
        public event Action Healed;
        public Ride Riding => _ride;
        public bool Works => _work.Going;
        public float Progress => _work.Progress;
        private Steed Horse => Steed.Here;
        private readonly HelpingUp _help = new HelpingUp();
        private float _talked;
        private bool Owns => Horse != null && Horse.Master == _self;

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            _body = player.GetComponent<SwordAnimator>();
            var bones = player.GetComponentInChildren<Animator>();
            _size = bones.transform.lossyScale.y;
            talk.AsideTaken += Take;
            _work.Takes += () => { if (Horse != null) Horse.Blow(); };
            _work.Pulls += () => AudioSource.PlayClipAtPoint(winds, _body.RightFist, .55f);
            _work.Ties += Heal;
            _help.Up += () => { if (Horse != null) Horse.IsHelped(); };
        }

        /// <summary>It is his already: the story goes on from another day.</summary>
        public void HasHorse(Vector3 at, float yaw)
        {
            Steed horse = Horse != null ? Horse : FindFirstObjectByType<Steed>(FindObjectsInactive.Include);
            horse.transform.SetParent(null, true); // it may still be hidden, with the place of the story it belongs to
            horse.gameObject.SetActive(true);
            horse.BelongsTo(_self);
            horse.Place(at, yaw);
        }

        private void Take()
        {
            if (!talk.IsAsideOf(this) || Horse == null) return;
            talk.OfferAside(this, "");
            if (!Owns) { SeeToTheLeg(); return; }
            if (Horse.IsDown) { HelpsItUp(); return; }
            _ride = new Ride(player, Horse, cameraRig);
            if (!player.Begin(_ride)) _ride = null;
        }

        private void Update()
        {
            _sinceWhistle += Time.deltaTime;
            if (_ride != null && (_ride.IsOver || !player.Labours)) { _ride.Throw(); _ride = null; }
            if (_ride != null && _self.Fighter.IsDead) _ride.Throw();
            if (_ride != null && Horse != null && Horse.IsDown) GoesDown();
            _talked = talk.Busy || player.Partner != null ? 0f : _talked + Time.deltaTime;
            player.Rides = _ride != null && _ride.Mounted;
            bool free = player.isActiveAndEnabled && _self.Target == null && _self.Fighter.CanAct && !player.StandsStill && player.Partner == null && !player.Works && !player.PicksUp && !player.Sits && !talk.Busy && !player.IsKept && _talked > .8f; // not in the middle of a conversation, nor between two of its parts
            if (player.Intent.Whistle && Owns && !player.Rides && !player.Labours && !_self.Fighter.IsDead && _sinceWhistle > WhistleRests && !GameTime.Paused)
            {
                _sinceWhistle = 0f;
                AudioSource.PlayClipAtPoint(whistle, _body.transform.position + Vector3.up * 1.6f * _size, .9f);
                Horse.Whistled();
            }
            // Whatever else there is to do here comes first: the horse can be mounted anywhere.
            talk.OfferAside(this, _ride == null && talk.Aside.Length > 0 && !talk.IsAsideOf(this) ? "" : Offer(free));
        }

        /// <summary>He goes to its head, takes the reins and gets it up.</summary>
        private void HelpsItUp()
        {
            Vector3 head = Horse.Body.Head.position, away = Vector3.ProjectOnPlane(head - Horse.transform.position, Vector3.up).normalized;
            player.Work(_help, head + away * .55f, -away, () => Posture.PickingUp(_help.Progress), () => Picking.Weight(_help.Progress));
        }

        /// <summary>It goes down under him.</summary>
        private void GoesDown()
        {
            Vector3 from = player.transform.position, side = Horse.transform.right;
            Vector3 to = Horse.transform.position + side * 1.9f + Horse.transform.forward * .5f;
            if (!HorseGround.At(to, out to, out _) || Physics.Linecast(from + Vector3.up, to + Vector3.up * .6f, Layers.Scenery, QueryTriggerInteraction.Ignore)) to = Horse.transform.position + side * 1.1f;
            _ride.Throw();
            _ride = null;
            player.Rides = false;
            player.Falls(new Tumble(_self, _body, from, to, Quaternion.LookRotation(-side)));
        }

        private string Offer(bool free)
        {
            if (_ride != null) return _ride.InSaddle && Horse.Motor.Speed < .6f ? "E  Get off" : "";
            if (!free || player.Labours || Horse == null) return "";
            if (Owns && Horse.IsDown) return Horse.Hurt.Down >= 1f && !player.IsAttacked && !Horse.InDanger && Vector3.Distance(player.transform.position, Horse.Body.Head.position) < 2.2f ? "E  Help the horse up" : "";
            if (Owns && Horse.Hurt.Down > 0f) return "";
            if (Owns) return Horse.Motor.Speed < .5f && Vector3.Distance(player.transform.position, Horse.transform.position) < Reach && Ride.HasRoom(player, Horse, cameraRig) ? "E  Get on the horse" : "";
            if (!MayHeal) return "";
            Vector3 to = Horse.Bandage.Middle - player.transform.position;
            to.y = 0f;
            return to.magnitude < 1.7f ? "E  Bandage its leg" : "";
        }

        private void LateUpdate()
        {
            if (GameTime.Paused) return;
            if (_ride != null) _ride.Sit(Time.deltaTime);
        }

        // ------------------------------------------------ the bandage
        private void SeeToTheLeg()
        {
            Transform horse = Horse.transform;
            Vector3 leg = Horse.Bandage.Middle, stand = leg + horse.right * (HorseBody.HurtSide * .46f);
            Horse.Body.Stranger = player.transform;
            if (!player.Work(_work, stand, leg - stand, Pose, () => Bandaging.Weight(_work.Progress))) { Horse.Body.Stranger = null; return; }
            Horse.Bandage.Begin(_work, _body);
            _shot = 0f;
            cameraRig.Director = Film;
        }

        /// <summary>From before him, low under the belly of the horse, where his hands and the leg are seen; it swings round him there and back.</summary>
        private void Film(Camera view)
        {
            const float swings = .9f;
            bool on = _work.Going && _work.Progress > 0f && _work.Progress < Bandaging.Tied + .03f;
            _shot = Mathf.MoveTowards(_shot, on ? 1f : 0f, GameTime.Step / swings);
            if (_shot <= 0f && !_work.Going) { cameraRig.Director = null; hud.Quiet = false; return; }
            hud.Quiet = true;
            Transform horse = Horse.transform;
            Vector3 leg = Horse.Bandage.Middle, outside = horse.right * HorseBody.HurtSide, at = leg + outside * .17f + Vector3.up * .22f, eye = leg + outside * .12f + horse.forward * 1.08f + Vector3.up * .10f;
            if (HorseGround.At(eye, out Vector3 ground, out _)) eye.y = Mathf.Max(eye.y, ground.y + .28f);
            float share = Mathf.SmoothStep(0f, 1f, _shot);
            view.transform.GetPositionAndRotation(out Vector3 from, out Quaternion looks);
            view.transform.SetPositionAndRotation(Vector3.Lerp(from, eye, share) + (outside * .9f + horse.forward * .5f) * Mathf.Sin(share * Mathf.PI), Quaternion.Slerp(looks, Quaternion.LookRotation(at - eye), share));
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, 58f, share);
        }
        private float _shot;

        private Vector3 Seen(Vector3 point) => Quaternion.Inverse(player.transform.rotation) * (point - player.transform.position) / _size;

        private Posture Pose()
        {
            Horse.Bandage.Hands(_work.Progress, out Vector3 left, out Vector3 right);
            return RidingPosture.Bandaging(_work.Progress, Seen(left), Seen(right));
        }

        private void Heal()
        {
            Horse.Body.Stranger = null;
            MayHeal = false;
            Horse.BelongsTo(_self);
            Healed?.Invoke();
        }
    }
}
