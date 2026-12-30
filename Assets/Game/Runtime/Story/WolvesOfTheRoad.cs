using System;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>Three wolves between the ruined house and the village in the forest (<see cref="WolfPack"/>). They howl when Ren comes near, then they come, all of them; on horseback he can outrun them.</summary>
    [DefaultExecutionOrder(-5)]
    public sealed class WolvesOfTheRoad : MonoBehaviour
    {
        private const float Wakes = 130f, Sleeps = 165f;
        private static readonly Vector3[] Beds = { new Vector3(0f, 0f, 0f), new Vector3(3.2f, 0f, 2.4f), new Vector3(-1.2f, 0f, 4.1f) };

        [SerializeField] private PlayerController player;
        [SerializeField] private RegionStreamer streamer;
        [SerializeField] private GameSession session;
        [SerializeField] private BeastFighter wolf;

        private readonly BeastFighter[] _wolves = new BeastFighter[3];
        private readonly float[] _next = new float[3];
        private WolfPack _pack;
        private Action<string> _keeps;
        private Combatant _self;
        private bool _struck;

        public WolfPack Pack => _pack;
        public BeastFighter[] Wolves => _wolves;
        public bool Ready => _wolves[2] != null && _wolves[0].gameObject.activeSelf;
        public static Vector3 Den => new Vector3(CedarRoad.Wolves.X, 0f, CedarRoad.Wolves.Z);
        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
        private static bool Asked(string what) => Array.IndexOf(Environment.GetCommandLineArgs(), what) >= 0;

        private void Awake() => _self = player.GetComponent<Combatant>();
        private void Start() { if (Asked("-bearcheck") || Asked("-forest") && !ForestWatch.Measures) Open("", null); }

        public void Open(string kept, Action<string> keeps)
        {
            if (_pack != null) return;
            (_pack, _keeps) = (WolfPack.From(kept), keeps);
            session.WokeUp += Again;
        }

        private void Update()
        {
            if (_pack == null || !streamer.Ready || !player.isActiveAndEnabled) return;
            float far = Flat(player.transform.position - Den), dt = Time.deltaTime;
            if (_wolves[2] == null)
            {
                // The rest of the pack was driven off on another day.
                if (_pack.IsOver || far > Wakes || TollGate.Earth(Den).y == 0f) return;
                SetUp();
            }
            bool sleeps = far > (_wolves[0].gameObject.activeSelf ? Sleeps : Wakes);
            if (_wolves[0].gameObject.activeSelf == sleeps) foreach (BeastFighter one in _wolves) one.gameObject.SetActive(!sleeps && !(_pack.IsOver && !one.IsDead));
            if (sleeps || GameTime.Paused || dt <= 0f || _self.Fighter.IsDead) return;

            int alive = 0;
            foreach (BeastFighter one in _wolves) if (!one.IsDead) alive++;
            if (_pack.Tick(far, alive, _wolves.Length, _struck)) Changes();
            _struck = false;
            for (int i = 0; i < _wolves.Length; i++) if (!_wolves[i].IsDead) Leads(i, dt);
        }

        private void SetUp()
        {
            for (int i = 0; i < _wolves.Length; i++)
            {
                BeastFighter one = _wolves[i] = Instantiate(wolf, TollGate.Earth(Den + Beds[i]), Quaternion.identity, transform);
                one.Self.Fighter.StrikeReceived += (outcome, contact) => _struck = true;
                Lies(i);
            }
        }

        private void Lies(int i)
        {
            _wolves[i].PutAt(TollGate.Earth(Den + Beds[i]), i * 130f + 40f);
            _next[i] = 1.5f + i * 2.3f;
        }

        private void Changes()
        {
            if (_pack.Mood == PackMood.Warns) { _wolves[0].Shows(BeastDeed.Howl); (_next[0], _next[1]) = (12f, 3f); }
            if (_pack.IsOver) _keeps?.Invoke(_pack.Kept);
        }

        private void Leads(int i, float dt)
        {
            BeastFighter one = _wolves[i];
            bool hunts = _pack.Mood == PackMood.Hunts;
            (one.OutOfReach, one.Body.Threatens, one.Prey) = (player.Rides, hunts, hunts ? _self : null);
            one.Body.Stranger = _pack.Mood == PackMood.Warns || hunts ? player.transform : null;
            if (hunts) return;
            if (_pack.IsOver)
            {
                // Away from him into the wood, until nobody sees it any more.
                Vector3 from = Vector3.ProjectOnPlane(one.transform.position - player.transform.position, Vector3.up);
                (one.Goal, one.Pace) = (one.transform.position + from.normalized * 12f, 8f);
                if (from.magnitude > 60f && one.gameObject.activeSelf) one.gameObject.SetActive(false);
                return;
            }
            Vector3 bed = Den + Beds[i];
            bool home = Flat(bed - one.transform.position) < 1.5f;
            (one.Goal, one.Pace) = (home ? (Vector3?)null : bed, 2.6f);
            if (!home || (_next[i] -= dt) > 0f) return;
            if (_pack.Mood == PackMood.Warns) { one.Faces = player.transform.position; if (i == 1) one.Shows(BeastDeed.Howl); }
            else one.Shows(i % 2 == 0 ? BeastDeed.Listen : BeastDeed.Sniff);
            _next[i] = 11f + i * 2f;
        }

        private void Again()
        {
            if (_pack.IsOver || _wolves[2] == null) return;
            _pack.Again();
            for (int i = 0; i < _wolves.Length; i++) { _wolves[i].gameObject.SetActive(true); _wolves[i].Again(); Lies(i); }
        }
    }
}
