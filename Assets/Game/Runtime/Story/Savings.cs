using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>The little shrine beside the high road: whoever prays there finds money that nobody misses.</summary>
    public sealed class Savings : MonoBehaviour
    {
        private const string Shrine = "shrine";
        private const float Near = 1.7f, Stands = 1.25f;

        [SerializeField] private PlayerController player;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private Hud hud;
        [SerializeField] private GameObject coins;

        private readonly Praying _prays = new Praying();
        private Combatant _self;
        private Transform _hand, _lies;
        private bool _open;
        private float _looks;
        private StoryPlace _shrine;
        private bool _atShrine, _prayed;

        /// <summary>From now on it can be found.</summary>
        public void Open()
        {
            if (_open) return;
            _open = true;
            talk.AsideTaken += Take;
        }

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            _hand = player.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
        }

        private void Start() { if (TollGate.ByItself) Open(); }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        private void Update()
        {
            if (!_open || !player.isActiveAndEnabled || GameTime.Paused) return;
            if ((_looks -= Time.deltaTime) <= 0f)
            {
                _looks = .5f;
                _shrine = StoryPlace.IfThere(CedarRoad.Shrine);
            }
            if (_prayed && !player.Works) Rises();
            bool free = !talk.Busy && !player.Works && !player.PicksUp && !player.Labours && !player.Rides && !player.Sits && _self.Target == null && !_self.Fighter.IsDead;
            Vector3 here = player.transform.position;
            _atShrine = _shrine != null && Flat(Before - here) < Near;
            talk.OfferAside(this, !free || !_atShrine ? "" : _lies != null ? "E  Take the coins" : "E  Pray");
        }

        private Vector3 Before => _shrine.transform.position + _shrine.transform.forward * Stands;

        private void Take()
        {
            if (!talk.IsAsideOf(this)) return;
            if (_lies != null) TakeOffering();
            else if (player.Work(_prays, Before, -_shrine.transform.forward, () => Posture.BeforeAShrine(Praying.Bows(_prays.Progress), Praying.Joins(_prays.Progress), Praying.Palms(_prays.Progress)), () => Praying.Weight(_prays.Progress))) _prayed = true;
        }

        /// <summary>His head was down for a while. Now he sees what lies at the foot of the stone.</summary>
        private void Rises()
        {
            _prayed = false;
            if (_self.Fighter.IsDead || player.Pack.HasEmptied(Shrine) || _lies != null || _shrine == null) return;
            Transform stone = _shrine.transform;
            Vector3 at = Ground(stone.position + stone.forward * .84f + stone.right * .16f);
            _lies = Instantiate(coins, at + Vector3.up * .004f, Quaternion.Euler(0f, 40f, 0f)).transform;
            TakeOffering();
        }

        private void TakeOffering()
        {
            Transform money = _lies;
            player.PickUp(money.position, () => Carry(money), () =>
            {
                if (player.Pack.Empties(Shrine, Toll.AtShrine)) hud.Found(Find.Offering(Toll.AtShrine).In(player.Pack));
                Destroy(money.gameObject);
                _lies = null;
            });
        }

        private void Carry(Transform thing) => InHand(thing, _hand, player.transform);

        /// <summary>What he took hangs in the fist.</summary>
        internal static void InHand(Transform thing, Transform hand, Transform body)
        {
            if (thing == null) return;
            thing.SetParent(hand, true);
            thing.SetPositionAndRotation(hand.position + (hand.GetChild(0).position - hand.position).normalized * .09f + Vector3.down * .035f, Quaternion.LookRotation(Vector3.up, body.forward));
        }

        internal static Vector3 Ground(Vector3 at) => Physics.Raycast(at + Vector3.up * 1.2f, Vector3.down, out RaycastHit hit, 5f, Layers.Scenery, QueryTriggerInteraction.Ignore) ? hit.point : at;
    }
}
