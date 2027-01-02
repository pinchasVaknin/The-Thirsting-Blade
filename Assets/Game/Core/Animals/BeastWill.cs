using System;

namespace Game.Core
{
    /// <summary>How a beast fights, as numbers: metres, seconds, degrees. Nothing here knows how it moves, so its movements can be changed without touching this.</summary>
    [Serializable]
    public struct BeastStyle
    {
        /// <summary>So near, measured from middle to middle, it bites or strikes; and it does not come nearer.</summary>
        public float Reaches, Stops;
        /// <summary>From so far to so far it leaps. 0, 0: it never does.</summary>
        public float LeapsFrom, LeapsTo;
        /// <summary>Between two attacks it goes round him at this distance. 0: it stands and faces him.</summary>
        public float Circles;
        public float ShortestPause, LongestPause;
        /// <summary>It must look at him so exactly before it strikes.</summary>
        public float Aims;
    }

    public enum BeastWish { Waits, Closes, Circles, Strikes, Leaps, Backs, Charges }

    /// <summary>What a beast that is after somebody wants from moment to moment: come up, bite, spring away, go round him, come again. It waits for nobody's turn.</summary>
    public sealed class BeastWill
    {
        /// <summary>How often it comes with a leap instead of a bite; the user likes that and wants to see it often.</summary>
        private const float LeapsAtAll = .7f;
        /// <summary>A wounded one that can leap runs back so many metres, for so many seconds at most; then it comes at a run and leaps, or gives that up after a while.</summary>
        public const float BacksTo = 6.5f;
        private const float BacksFor = 2.6f, ChargesFor = 3.5f;

        private readonly BeastStyle _style;
        private readonly Random _chance;
        private float _pause;
        private bool _wantsToLeap;
        private float _backs, _charges;

        public BeastWill(BeastStyle style, int seed)
        {
            (_style, _chance) = (style, new Random(seed));
            Rests();
        }

        /// <summary>Which way round it goes: 1 or -1.</summary>
        public int Side { get; private set; } = 1;

        /// <summary>It was hit, or its attack is over: for a while it keeps its distance.</summary>
        public void Rests()
        {
            _pause = _style.ShortestPause + (_style.LongestPause - _style.ShortestPause) * (float)_chance.NextDouble();
            _wantsToLeap = _style.LeapsTo > 0f && _chance.NextDouble() < LeapsAtAll;
            Side = _chance.NextDouble() < .5 ? -1 : 1;
        }

        /// <summary>It is wounded: whoever leaps draws back, takes a run and comes again through the air.</summary>
        public void IsHurt()
        {
            Rests();
            if (_style.LeapsTo > 0f) (_backs, _charges) = (BacksFor, ChargesFor);
        }

        /// <param name="off">Degrees between where it looks and where he is.</param>
        /// <param name="outOfReach">He sits on a horse: it goes round him and does not attack.</param>
        public BeastWish Tick(float dt, float distance, float off, bool outOfReach)
        {
            if (outOfReach) _backs = _charges = 0f;
            if (_backs > 0f)
            {
                _backs = distance >= BacksTo ? 0f : _backs - dt;
                return BeastWish.Backs;
            }
            if (_charges > 0f)
            {
                _charges -= dt;
                if (distance < _style.LeapsFrom) _charges = 0f; // he has come too near for it
                else if (distance <= _style.LeapsTo && off <= _style.Aims) return Begins(BeastWish.Leaps);
                else return BeastWish.Charges;
            }
            _pause -= dt;
            if (outOfReach || _pause > 0f) return _style.Circles > 0f ? BeastWish.Circles : distance > _style.Reaches * 1.6f ? BeastWish.Closes : BeastWish.Waits;
            if (off <= _style.Aims)
            {
                if (_wantsToLeap && distance >= _style.LeapsFrom && distance <= _style.LeapsTo) return Begins(BeastWish.Leaps);
                if (distance <= _style.Reaches) return Begins(BeastWish.Strikes);
            }
            return distance > _style.Stops ? BeastWish.Closes : BeastWish.Waits;
        }

        private BeastWish Begins(BeastWish wish) { _charges = 0f; Rests(); return wish; }
    }

    public enum HuntStage { Before, Fights, Saved, Lost }

    /// <summary>
    /// The hunter who went after the bear (Docs/Later.md): he lies wounded before it, and it is about to kill him. Ren comes by and steps in, or does not. Nobody asks him, and he has not long.
    /// </summary>
    public sealed class BearHunt
    {
        /// <summary>So near (metres to the bear) Ren sees it, and from then on the hunter has so many seconds.</summary>
        public const float Seen = 42f, Lives = 21f;
        /// <summary>So near the bear turns on Ren; so far it lets him go and turns back to the hunter.</summary>
        public const float Minds = 8.5f, LetsGo = 38f;
        /// <summary>By this it is remembered that Ren has taken its pelt (<see cref="Pack.HasEmptied"/>).</summary>
        public const string Pelt = "bear_pelt";

        public HuntStage Stage { get; private set; }
        public bool BearIsDead { get; private set; }
        /// <summary>It has left the hunter for Ren.</summary>
        public bool OnRen { get; private set; }
        public float Left { get; private set; } = Lives;
        public bool IsKept => Stage >= HuntStage.Saved;

        /// <summary>What the story keeps: S or L, and D for a dead bear. Empty while nothing is decided.</summary>
        public string Kept => !IsKept ? "" : (Stage == HuntStage.Saved ? "S" : "L") + (BearIsDead ? "D" : "");

        public static BearHunt From(string kept) => string.IsNullOrEmpty(kept) ? new BearHunt()
            : new BearHunt { Stage = kept[0] == 'S' ? HuntStage.Saved : HuntStage.Lost, BearIsDead = kept.Length > 1 };

        /// <param name="distance">Metres between Ren and the bear.</param>
        /// <returns>True in the moment in which it kills the hunter.</returns>
        public bool Tick(float dt, float distance)
        {
            if (BearIsDead) return false;
            if (Stage == HuntStage.Before && distance < Seen) Stage = HuntStage.Fights;
            if (Stage == HuntStage.Before || Stage == HuntStage.Saved) return false;
            if (OnRen) OnRen = distance < LetsGo;
            else if (distance < Minds) OnRen = true;
            if (Stage != HuntStage.Fights || OnRen) return false;
            Left -= dt;
            if (Left > 0f) return false;
            Stage = HuntStage.Lost;
            return true;
        }

        /// <summary>A sword or an arrow has reached it.</summary>
        public void BearIsHurt()
        {
            if (BearIsDead) return;
            if (Stage == HuntStage.Before) Stage = HuntStage.Fights;
            OnRen = true;
        }

        public void BearDies()
        {
            (BearIsDead, OnRen) = (true, false);
            if (Stage != HuntStage.Lost) Stage = HuntStage.Saved;
        }

        /// <summary>Ren was beaten and wakes up elsewhere: it is as if he had not been there. What is decided stays.</summary>
        public void Again()
        {
            OnRen = false;
            if (Stage == HuntStage.Fights) (Stage, Left) = (HuntStage.Before, Lives);
        }
    }

    public enum PackMood { Rests, Warns, Hunts, Flees }

    /// <summary>Wolves beside the road: they howl before they come, and break off when most of them are dead or he is far enough from where they live.</summary>
    public sealed class WolfPack
    {
        /// <summary>Metres from where they live: they howl, they come, they let him go.</summary>
        public const float Howls = 62f, Comes = 30f, LetsGo = 75f;

        public PackMood Mood { get; private set; }
        public bool IsOver => Mood == PackMood.Flees;
        public string Kept => IsOver ? "W" : "";
        public static WolfPack From(string kept) => new WolfPack { Mood = string.IsNullOrEmpty(kept) ? PackMood.Rests : PackMood.Flees };

        /// <param name="far">Metres between Ren and where they live.</param>
        /// <returns>True when they change their mind.</returns>
        public bool Tick(float far, int alive, int all, bool struck)
        {
            PackMood was = Mood;
            if (Mood == PackMood.Flees) return false;
            if (alive * 2 < all) Mood = PackMood.Flees;
            else if (Mood == PackMood.Hunts) { if (far > LetsGo) Mood = PackMood.Rests; }
            else if (struck || far < Comes) Mood = PackMood.Hunts;
            else if (far < Howls) Mood = PackMood.Warns;
            else if (far > LetsGo) Mood = PackMood.Rests;
            return Mood != was;
        }

        public void Again() { if (!IsOver) Mood = PackMood.Rests; }
    }

    /// <summary>What Matahei says. A proposal of ours, not from Docs/Story.md.</summary>
    public static class HuntWords
    {
        public const string Hunter = "Matahei";
        public const string ShutsEyes = "E  Close its eyes", TakesPelt = "E  Take its pelt";
        public const string NoKnife = "A good pelt. With a knife I could take it.";
        public const string CallsOut = "Here! Over here! It has my leg!";
        /// <summary>Before the empty hut, behind it, and where the tracks of the bear begin.</summary>
        public static readonly string[] Traces = { "A hunter lives here. Nobody in. The ashes are still warm.", "Footprints, behind the hut. He went into the wood.", "And something heavy went after him." };
        public const string Remark = "The roof can wait. The leg cannot.";

        public static Dialogue Thanks => Dialogue.Of(@"Matahei: Is it dead? Look at its eyes. Not at me. At its eyes.
Ren: It is dead.
Matahei: Three days I went after it. This morning it went after me.
Ren: Can you walk?
Matahei: To my hut, yes. I have walked it on worse legs.
Matahei: Nobody comes this far in. How did you find me?
Ren: You left tracks behind your hut.
Matahei: So did the bear. Most people turn round when they see those.
Matahei: And that one, do not leave it to rot. Then it was killed for nothing.
Matahei: Take my knife. I have another. Go in from the back, one long cut, and pull with the fist, not with the blade. Then the pelt comes off whole.
Ren: A good knife.
Matahei: Keep it sharp, and it stays one.
Matahei: Come and see me when I can stand straight. There are things about a bow that nobody showed you. I saw how you carry it.");

        /// <summary>For whoever had thanks from him on a day on which he had no knife to give yet.</summary>
        public static Dialogue Knife => Dialogue.Of(@"Matahei: One more thing. Take my knife. I have another.
Matahei: Go in from the back, one long cut, and pull with the fist, not with the blade. Then the pelt comes off whole.
Ren: A good knife.
Matahei: Keep it sharp, and it stays one.");
    }
}
