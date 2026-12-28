using System;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>What there is between Ren and the horse: he takes the stone out of its hoof, gets on and off it and whistles for it.</summary>
    [DefaultExecutionOrder(95)] // after the horse, before the body of whoever sits on it
    public sealed class Horsemanship : MonoBehaviour
    {
        private const float Reach = 1.75f, WhistleRests = 1.5f;

        [SerializeField] private PlayerController player;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private Hud hud;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private AudioClip whistle, stoneOut;

        private readonly HoofStone _work = new HoofStone();
        private Combatant _self;
        private SwordAnimator _body;
        private Transform _hand, _stone;
        private Ride _ride;
        private float _sinceWhistle = 9f, _size;
        private Vector3 _falls;
        private float _lies = -1f;

        /// <summary>The story lets him see to the lame horse.</summary>
        public bool MayHeal { get; set; }
        /// <summary>The horse goes well again.</summary>
        public event Action Healed;
        public Ride Riding => _ride;
        public bool Works => _work.Going;
        public float Progress => _work.Progress;
        private Steed Horse => Steed.Here;
        private bool Owns => Horse != null && Horse.Master == _self;

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            _body = player.GetComponent<SwordAnimator>();
            var bones = player.GetComponentInChildren<Animator>();
            _hand = bones.GetBoneTransform(HumanBodyBones.RightHand);
            _size = bones.transform.lossyScale.y;
            talk.AsideTaken += Take;
            _work.StoneOut += () => { AudioSource.PlayClipAtPoint(stoneOut, _hand.position, .7f); if (Horse != null) Horse.Blow(); };
            _work.Throws += Throw;
            _work.Sound += Heal;
        }

        /// <summary>It is his already: the story goes on from another day.</summary>
        public void HasHorse(Vector3 at, float yaw)
        {
            Steed horse = Horse != null ? Horse : FindFirstObjectByType<Steed>(FindObjectsInactive.Include);
            horse.BelongsTo(_self);
            if (Stone != null) Stone.gameObject.SetActive(false);
            Horse.Place(at, yaw);
        }

        private Transform Stone => _stone != null || Horse == null ? _stone : _stone = Array.Find(Horse.GetComponentsInChildren<Transform>(true), t => t.name == Steed.StoneName);

        private void Take()
        {
            if (!talk.IsAsideOf(this) || Horse == null) return;
            talk.OfferAside(this, "");
            if (!Owns) { SeeToTheHoof(); return; }
            _ride = new Ride(player, Horse, cameraRig);
            if (!player.Begin(_ride)) _ride = null;
        }

        private void Update()
        {
            _sinceWhistle += Time.deltaTime;
            if (_ride != null && (_ride.IsOver || !player.Labours)) { _ride.Throw(); _ride = null; }
            if (_ride != null && _self.Fighter.IsDead) _ride.Throw();
            player.Rides = _ride != null && _ride.Mounted;
            hud.Riding = player.Rides;
            hud.HasHorse = Owns;
            bool free = player.isActiveAndEnabled && _self.Target == null && _self.Fighter.CanAct && !player.StandsStill && player.Partner == null && !player.Works && !player.PicksUp && !player.Sits && !talk.Busy;
            if (player.Intent.Whistle && Owns && !player.Rides && !player.Labours && !_self.Fighter.IsDead && _sinceWhistle > WhistleRests && !GameTime.Paused)
            {
                _sinceWhistle = 0f;
                AudioSource.PlayClipAtPoint(whistle, _body.transform.position + Vector3.up * 1.6f * _size, .9f);
                Horse.Whistled();
            }
            talk.OfferAside(this, Offer(free));
            if (_lies >= 0f) StoneFalls(Time.deltaTime);
        }

        private string Offer(bool free)
        {
            if (_ride != null) return _ride.InSaddle && Horse.Motor.Speed < .6f ? "E  Get off" : "";
            if (!free || player.Labours || Horse == null) return "";
            if (Owns) return Horse.Motor.Speed < .5f && Vector3.Distance(player.transform.position, Horse.transform.position) < Reach && Ride.HasRoom(player, Horse, cameraRig) ? "E  Get on the horse" : "";
            if (!MayHeal) return "";
            Vector3 to = Horse.Body.HurtHoof.position - player.transform.position;
            to.y = 0f;
            return to.magnitude < 1.7f ? "E  See to its leg" : "";
        }

        private void LateUpdate()
        {
            if (GameTime.Paused) return;
            CarryStone();
            if (_ride != null) _ride.Sit(Time.deltaTime);
        }

        // ------------------------------------------------ the stone
        private void SeeToTheHoof()
        {
            Transform horse = Horse.transform;
            Vector3 hoof = Horse.Body.HurtHoof.position, side = horse.right * HorseBody.HurtSide;
            // Beside the leg and a little behind it, turned to where the hoof will be.
            Vector3 held = hoof - horse.forward * .17f, stand = held + side * .50f - horse.forward * .10f;
            Horse.Body.Stranger = player.transform;
            if (!player.Work(_work, stand, held - stand, Pose, () => HoofStone.Weight(_work.Progress))) { Horse.Body.Stranger = null; return; }
            _shot = 0f;
            cameraRig.Director = Film;
        }

        /// <summary>From before him, where his hands and the hoof are seen; it swings there and back.</summary>
        private void Film(Camera view)
        {
            const float swings = .9f;
            bool on = _work.Going && _work.Progress > 0f && _work.Progress < HoofStone.Stands;
            _shot = Mathf.MoveTowards(_shot, on ? 1f : 0f, GameTime.Step / swings);
            if (_shot <= 0f && !_work.Going) { cameraRig.Director = null; hud.Quiet = false; return; }
            hud.Quiet = true;
            Transform horse = Horse.transform;
            Vector3 at = horse.position + horse.right * (HorseBody.HurtSide * .30f) - horse.forward * .80f + Vector3.up * .62f, eye = at + horse.right * (HorseBody.HurtSide * 1.45f) + horse.forward * 1.45f + Vector3.up * .45f;
            if (HorseGround.At(eye, out Vector3 ground, out _)) eye.y = Mathf.Max(eye.y, ground.y + .5f);
            float share = Mathf.SmoothStep(0f, 1f, _shot);
            view.transform.GetPositionAndRotation(out Vector3 from, out Quaternion looks);
            view.transform.SetPositionAndRotation(Vector3.Lerp(from, eye, share), Quaternion.Slerp(looks, Quaternion.LookRotation(at - eye), share));
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, 42f, share);
        }
        private float _shot;

        private Vector3 Seen(Vector3 point) => Quaternion.Inverse(player.transform.rotation) * (point - player.transform.position) / _size;

        private Posture Pose()
        {
            HorseBody horse = Horse.Body;
            horse.LegHeld = HoofStone.Lift(_work.Progress);
            Vector3 sole = horse.HurtSole(out Vector3 way), pastern = horse.HurtHoof.position;
            return RidingPosture.TakingAStone(_work.Progress, Seen(pastern), Seen(sole + way * .02f));
        }

        private void Throw()
        {
            if (Stone == null) return;
            Stone.SetParent(null, true);
            _falls = player.transform.forward * -.5f + player.transform.right * 1.3f + Vector3.up * 1.2f;
            _lies = 0f;
        }

        private void StoneFalls(float dt)
        {
            _falls += Physics.gravity * dt;
            Vector3 next = Stone.position + _falls * dt;
            if (HorseGround.At(new Vector3(next.x, player.transform.position.y, next.z), out Vector3 ground, out _) && next.y <= ground.y + .012f) { next.y = ground.y + .012f; _lies = -1f; }
            Stone.position = next;
        }

        /// <summary>Where the stone is while he has it: with the fingers that hold it.</summary>
        private void CarryStone()
        {
            if (Stone == null || !_work.Going || _work.Progress < HoofStone.Out || _work.Progress >= HoofStone.Thrown) return;
            Stone.position = Vector3.Lerp(Stone.position, _hand.position + (_body.RightFist - _hand.position) * 1.25f, .5f);
        }

        private void Heal()
        {
            Horse.Body.LegHeld = 0f;
            Horse.Body.Stranger = null;
            MayHeal = false;
            Horse.BelongsTo(_self);
            Healed?.Invoke();
        }
    }
}
