using System;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// The people of the village in the forest and how they take it that Ren is there (<see cref="ForestVillage"/>): the headman steps into his way, the child is called in, and with the sword drawn whoever can run is gone.
    /// They live in land that comes and goes with the distance, so they are looked for anew each time it is there. Where they live: ForestVillagePlace.
    /// </summary>
    public sealed class ForestFolk : MonoBehaviour
    {
        /// <summary>Metres between Ren and the mother when she calls the child in: near enough that he hears it.</summary>
        private const float Heard = 27f;

        [SerializeField] private PlayerController player;
        [SerializeField] private TalkDirector talk;

        private readonly VillagerMind[] _all = new VillagerMind[ForestWords.Everybody.Length];
        private Combatant _self;
        private ForestVillage _village;
        private Func<string, bool> _hasTalked;
        private Func<string> _camp, _daikichi;
        private Dialogue _keptBack;
        private bool _open, _called;
        private float _look;

        public ForestVillage Village => _village;
        /// <summary>The land they live in is loaded.</summary>
        public bool AreThere => _village != null && _all[0] != null;
        public VillagerMind Of(string who) => _all[Array.IndexOf(ForestWords.Everybody, who)];

        public static Vector3 At(float right, float ahead) { (float x, float z) = CedarRoad.AtVillage(right, ahead); return TollGate.Earth(new Vector3(x, 0f, z)); }
        private static bool Asked(string what) => Array.IndexOf(Environment.GetCommandLineArgs(), what) >= 0;

        private void Awake() => _self = player.GetComponent<Combatant>();

        private void Start() { if (Asked("-hamletcheck") || Asked("-forest")) Open(null, null, null); }

        /// <param name="hasTalked">Has Ren heard this one out already, perhaps on another day?</param>
        /// <param name="camp">What has become of the camp of the bandits (<see cref="Encampment.Kept"/>).</param>
        /// <param name="daikichi">What has become of the man with the sandal (<see cref="Mender.Kept"/>).</param>
        public void Open(Func<string, bool> hasTalked, Func<string> camp, Func<string> daikichi) => (_open, _hasTalked, _camp, _daikichi) = (true, hasTalked, camp, daikichi);

        private void Update()
        {
            if (!_open || GameTime.Paused || !player.isActiveAndEnabled) return;
            if (_all[0] == null)
            {
                _village = null;
                if ((_look -= Time.deltaTime) > 0f) return;
                _look = .3f;
                if (!Find()) return;
                Arrive();
            }
            Vector3 here = player.transform.position;
            float far = new Vector2(here.x - CedarRoad.Village.X, here.z - CedarRoad.Village.Z).magnitude;
            switch (_village.Tick(Time.deltaTime, far, _self.SwordDrawn))
            {
                case VillageCall.Comes: Comes(); break;
                case VillageCall.Hides: Hides(); break;
                case VillageCall.ComesOut: ComesOut(); break;
                case VillageCall.Breathes: Breathes(); break;
            }
            VillagerMind mother = Of(ForestWords.WellWoman);
            if (_called || _village.Mood != VillageMood.Wary || talk.Busy || Vector3.Distance(mother.transform.position, here) > Heard) return;
            _called = true;
            talk.Murmur(ForestWords.CallsHerIn, ForestWords.WellWoman);
        }

        private bool Find()
        {
            foreach (VillagerMind who in VillagerMind.All)
            {
                int i = Array.IndexOf(ForestWords.Everybody, who.Name);
                if (i >= 0) _all[i] = who;
            }
            return Array.TrueForAll(_all, who => who != null);
        }

        private void Arrive()
        {
            (_village, _called, _keptBack) = (new ForestVillage(), false, null);
            foreach (VillagerMind who in _all)
            {
                // Two of them do not step back: one cannot see it, the other cannot walk.
                who.Wary = who.Name != ForestWords.Blind && who.Name != ForestWords.Rider;
                if (_hasTalked != null && _hasTalked(who.Name)) who.Talk = null;
            }
            Hear();
        }

        /// <summary>What they say goes by what they have heard; what has been begun goes on as it was.</summary>
        private void Hear()
        {
            CampNews news = ForestVillage.NewsOf(_camp?.Invoke());
            MenderStage man = Mender.From(_daikichi?.Invoke()).Stage;
            foreach (VillagerMind who in _all) if (who.Talk != null && !who.Talk.Begun) who.Talk = ForestWords.Talk(who.Name, news, man);
        }

        private void Comes()
        {
            Hear();
            VillagerMind headman = Of(ForestWords.Headman), child = Of(ForestWords.Girl);
            headman.Send("meets", StoryDirector.Unseen(headman.Head) && StoryDirector.Unseen(At(-1.9f, -3.5f) + Vector3.up * 1.6f));
            headman.Calls = headman.HasMuchToSay;
            Of(ForestWords.WellWoman).Send("well");
            // They hurry, or he is past before anybody has got up from the tea.
            headman.Runs = Of(ForestWords.WellWoman).Runs = child.Runs = true;
            child.Send("door");
        }

        private void Hides()
        {
            VillagerMind headman = Of(ForestWords.Headman);
            talk.Interrupt();
            // He stands where he stands, and speaks of nothing else.
            (_keptBack, headman.Talk, headman.Calls) = (headman.Talk, null, false);
            headman.Remark = ForestWords.PutItAway;
            talk.Murmur(ForestWords.PutItAway, ForestWords.Headman);
            foreach (string name in new[] { ForestWords.WellWoman, ForestWords.Girl, ForestWords.Sawyer })
            {
                VillagerMind who = Of(name);
                (who.Shuns, who.Runs) = (true, true);
                who.Send("inside");
            }
        }

        private void ComesOut()
        {
            Headman();
            if (!talk.Busy) talk.Murmur(ForestWords.Thanks, ForestWords.Headman);
            foreach (string name in new[] { ForestWords.WellWoman, ForestWords.Girl, ForestWords.Sawyer }) Of(name).Shuns = false;
            Of(ForestWords.Headman).Runs = Of(ForestWords.WellWoman).Runs = Of(ForestWords.Sawyer).Runs = false;
            Of(ForestWords.WellWoman).Send("well");
            Of(ForestWords.Girl).Send("door");
            Of(ForestWords.Sawyer).LetGo();
        }

        private void Headman()
        {
            VillagerMind headman = Of(ForestWords.Headman);
            if (_keptBack != null) (headman.Talk, _keptBack) = (_keptBack, null);
            headman.Remark = ForestWords.Remark(ForestWords.Headman);
            headman.Calls = headman.HasMuchToSay;
        }

        /// <summary>He is gone, and the day goes on.</summary>
        private void Breathes()
        {
            Headman();
            _called = false;
            foreach (VillagerMind who in _all)
            {
                (who.Shuns, who.Runs) = (false, false);
                who.LetGo();
            }
        }
    }
}
