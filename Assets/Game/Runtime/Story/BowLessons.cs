using System;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>The lesson of Matahei before his hut (<see cref="BowLesson"/>): he asks for his price, explains, and looks on while Ren shoots at the round of straw down the path.</summary>
    public sealed class BowLessons : MonoBehaviour
    {
        /// <summary>He has to have been away since the thanks. So near he pays; further off than this the lesson rests.</summary>
        private const float Away = 45f, Pays = 2.6f, Rests = 40f;
        /// <summary>The middle of the straw over the ground, and how far round it an arrow counts.</summary>
        public const float High = 1.18f, Round = .64f;
        public const string Target = "ArcheryTarget";

        [SerializeField] private PlayerController player;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private Hud hud;
        [SerializeField] private RenArcher archer;
        [SerializeField] private BearAttack bear;
        [SerializeField] private AudioClip coins;

        private readonly BowLesson _lesson = new BowLesson();
        private Transform _straw;
        private bool _away, _invited, _hadBow, _held;
        private float _look;

        public BowLesson Lesson => _lesson;
        public Transform Straw => _straw;
        public Vector3 Middle => _straw.position + Vector3.up * High;
        private VillagerMind Hunter => bear.Hunter;

        private void Awake()
        {
            talk.AsideTaken += Pay;
            archer.Shot += () => _held = archer.Breath.Holds;
            Arrow.Ended += Lands;
        }
        private void OnDestroy() => Arrow.Ended -= Lands;

        private void Update()
        {
            if (Saved.Breath) { if (_lesson.Stage != LessonOfTheBow.Learned) _lesson.Learned(); return; }
            string offer = "", how = "";
            if (!GameTime.Paused && player.isActiveAndEnabled && bear.MayTeach) Goes(ref offer, ref how);
            archer.Learns = _lesson.Stage is LessonOfTheBow.Breathes or LessonOfTheBow.Shoots;
            talk.OfferAside(this, offer);
            hud.Hold(this, how);
        }

        private void Goes(ref string offer, ref string how)
        {
            float far = Vector3.Distance(player.transform.position, Hunter.transform.position);
            if (far > Away || bear.ThankedBefore) _away = true;
            if (!_away || player.IsAttacked || far > Rests) return;
            switch (_lesson.Stage)
            {
                case LessonOfTheBow.Before:
                    if (!_invited || _hadBow != player.Pack.Bow)
                    {
                        if (talk.Busy) return;
                        (_invited, _hadBow) = (true, player.Pack.Bow);
                        Hunter.Talk = _hadBow ? BowLesson.Invites : BowLesson.NoBow;
                        return;
                    }
                    if (_hadBow && !Hunter.HasMuchToSay && !talk.Busy) _lesson.Asks();
                    return;
                case LessonOfTheBow.Asks:
                    if (talk.Busy || far > Pays) return;
                    offer = player.Pack.Coins >= BowLesson.Price ? BowLesson.PayCoins : WholePelts > 0 ? BowLesson.PayPelt : "";
                    if (offer.Length == 0) how = $"He asks for {BowLesson.Price} mon or a whole wolf pelt";
                    return;
                case LessonOfTheBow.Explains:
                    if (Hunter.HasMuchToSay || talk.Busy) return;
                    _lesson.HasExplained();
                    return;
                default:
                    if (!Find()) return;
                    if (player.Pack.Arrows == 0 && !archer.ArrowsLie && !talk.Busy && far < 9f) { player.Pack.TakeBow(6); talk.Murmur(BowLesson.TakeThese, HuntWords.Hunter); }
                    if (archer.InHand) how = _lesson.Stage == LessonOfTheBow.Breathes ? BowLesson.HowToHold : BowLesson.HowToShoot;
                    else how = "T  Take the bow in hand";
                    Says(_lesson.Tick(GameTime.Step, archer.Breath.Holds));
                    return;
            }
        }

        private int WholePelts => player.Pack.Of(Goods.WolfPelt) - player.Pack.Of(Goods.TornWolfPelt);

        private bool Find()
        {
            if (_straw != null) return true;
            if ((_look -= Time.deltaTime) > 0f) return false;
            _look = .5f;
            foreach (LODGroup thing in FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) if (thing.name.StartsWith(Target)) _straw = thing.transform;
            return _straw != null;
        }

        private void Pay()
        {
            if (!talk.IsAsideOf(this) || _lesson.Stage != LessonOfTheBow.Asks) return;
            if (player.Pack.Coins >= BowLesson.Price) player.Pack.Pays(BowLesson.Price);
            else if (WholePelts > 0) player.Pack.Gives(Goods.WolfPelt);
            else return;
            AudioSource.PlayClipAtPoint(coins, Hunter.transform.position + Vector3.up, .7f);
            _lesson.IsPaid();
            Hunter.Talk = BowLesson.Shows;
            Hunter.Calls = true; // he goes on by himself
        }

        private void Lands(Combatant who, bool aside)
        {
            if (_lesson.Stage != LessonOfTheBow.Shoots || who != null || _straw == null || archer.Last == null) return;
            Vector3 off = archer.Last.transform.position - Middle;
            Says(_lesson.IsShot(_held, off.magnitude < Round, Vector3.Distance(player.transform.position, _straw.position)));
            if (_lesson.Stage != LessonOfTheBow.Learned) return;
            Saved.Breath = true;
            archer.Learns = false;
            hud.Hold(this, "");
            hud.Found(new Find("scroll", "The held breath", "Shift, once the string is fully drawn. It is painted on the scroll now."));
        }

        private void Says(string what) { if (what != null) talk.Murmur(what, HuntWords.Hunter); }
    }
}
