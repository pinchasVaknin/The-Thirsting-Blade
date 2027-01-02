using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>The scenes of the first chapter, in the order in which they come (Docs/Story.md, section 7).</summary>
    public enum Scene { Path, Village, BoyGone, Clearing, Awakening, Freeing, After, Night, Morning }

    /// <summary>What Ume has asked for: nothing yet, he looks for it, he has it, she has it.</summary>
    public enum Errand { None, Gathers, Carries, Done }

    /// <summary>How it stands between Ren and Jubei.</summary>
    public enum Standoff { Away, Speaks, Waits, Fights, Dead }

    /// <summary>
    /// Where the first chapter stands: which scene it is, who has been talked with, and what brings the next scene. It knows distances and events, not the world.
    /// </summary>
    public sealed class BlackCloth
    {
        /// <summary>Scene 3 is set up only when Ren is so far from whoever he spoke with last: nobody may vanish before his eyes.</summary>
        public const float OutOfSight = 13f;
        public const float JubeiSpeaks = 9.5f, JubeiDraws = 3.3f, JubeiLetsGo = 10.5f, TokenForgotten = 14f;
        /// <summary>So many plants Ume wants.</summary>
        public const int Mugwort = 5;

        private readonly HashSet<string> _talked = new HashSet<string>();
        private readonly HashSet<string> _reached = new HashSet<string>();
        private bool _left;

        /// <summary>Where somebody begins again who left the game in this scene: a duel, a waking sword and a dream are gone through whole or not at all.</summary>
        public static Scene Again(Scene scene) => scene switch { Scene.Clearing => Scene.BoyGone, Scene.Awakening => Scene.BoyGone, Scene.Night => Scene.After, _ => scene };

        /// <param name="sofar">What <see cref="SoFar"/> said when the game was left in this scene.</param>
        public BlackCloth(Scene scene = Scene.Path, string sofar = "")
        {
            Scene = scene;
            RedCloth = scene > Scene.Village && scene < Scene.Awakening;
            if (scene > Scene.Awakening) (Standoff, ClothOn, HasToken) = (Standoff.Dead, false, true);
            if (scene > Scene.BoyGone) OnTheTrack = true;
            string[] parts = (sofar ?? "").Split('|');
            if (parts.Length != 3 || !Enum.TryParse(parts[0], out Scene then) || then != scene || !int.TryParse(parts[1], out int gathered)) return;
            foreach (string who in parts[2].Split(',')) if (who.Length > 0) _talked.Add(who);
            if (scene == Scene.BoyGone) OnTheTrack = _talked.Contains(Tracks);
            if (scene == Scene.Morning) (Passed, TollTold) = (Core.Toll.PassedIn(Toll), Toll.Length > 0);
            if (scene != Scene.Village) return;
            Gathered = Math.Max(0, Math.Min(Mugwort, gathered));
            RedCloth = _talked.Contains("Jinbei");
            Errand = _talked.Contains(Delivered) ? Errand.Done : !_talked.Contains("Ume") ? Errand.None : Gathered < Mugwort ? Errand.Gathers : Errand.Carries;
        }

        private const string Delivered = "Ume again", Tracks = "the tracks", Hoof = "the hoof";

        /// <summary>What has been done in this scene, in one line, to go on from another day.</summary>
        public string SoFar => $"{Scene}|{Gathered}|{string.Join(",", _talked)}";

        public Scene Scene { get; private set; }
        public Standoff Standoff { get; private set; }
        /// <summary>The black cloth is still on the sword, and nobody draws it.</summary>
        public bool ClothOn { get; private set; } = true;
        /// <summary>Jinbei has hung out the red cloth: somebody has come.</summary>
        public bool RedCloth { get; private set; }
        /// <summary>Raizo's token, and the key to the cage that hung beside it.</summary>
        public bool HasToken { get; private set; }
        public Errand Errand { get; private set; }
        /// <summary>He has seen the tracks of the cart that lead from the clearing to the camp.</summary>
        public bool OnTheTrack { get; private set; }
        /// <summary>He has left the Vale for the north.</summary>
        public bool OnTheRoad { get; private set; }

        public void GoesNorth() => OnTheRoad |= Scene == Scene.Morning;
        /// <summary>How much of the sword, and of Ren, belongs to what lives in it, 0..1: a step for every man it was made to drink.</summary>
        public float Corruption => Scene > Scene.Awakening ? .30f : 0f;
        /// <summary>Plants of mugwort he has.</summary>
        public int Gathered { get; private set; }

        /// <summary>The leg of the horse of Jubei is bandaged, and it is his.</summary>
        public bool HorseIsSound => Scene > Scene.Morning || Scene == Scene.Morning && _talked.Contains(Hoof);

        /// <summary>What has become of the trap at the overturned cart (<see cref="CartTrap.Kept"/>); empty before it is over.</summary>
        public string Cart
        {
            get { foreach (string one in _talked) if (one.StartsWith(CartIs)) return one.Substring(CartIs.Length); return ""; }
            set { if (Scene != Scene.Morning) return; _talked.RemoveWhere(one => one.StartsWith(CartIs)); if (value.Length > 0) _talked.Add(CartIs + value); }
        }
        private const string CartIs = "the cart ";

        /// <summary>What has become of the hunter and the bear (<see cref="BearHunt.Kept"/>), and of the wolves (<see cref="WolfPack.Kept"/>).</summary>
        public string Bear { get => KeptOf(BearIs); set => KeepOf(BearIs, value); }
        public string Wolves { get => KeptOf(WolvesAre); set => KeepOf(WolvesAre, value); }
        private const string BearIs = "the bear ", WolvesAre = "the wolves ";

        private string KeptOf(string what) { foreach (string one in _talked) if (one.StartsWith(what)) return one.Substring(what.Length); return ""; }
        private void KeepOf(string what, string value)
        {
            if (Scene != Scene.Morning) return;
            _talked.RemoveWhere(one => one.StartsWith(what));
            if (value.Length > 0) _talked.Add(what + value);
        }

        /// <summary>What has become of the camp of the bandits (<see cref="Encampment.Kept"/>); empty as long as they stand.</summary>
        public string Camp
        {
            get { foreach (string one in _talked) if (one.StartsWith(CampIs)) return one.Substring(CampIs.Length); return ""; }
            set { if (Scene != Scene.Morning) return; _talked.RemoveWhere(one => one.StartsWith(CampIs)); if (value.Length > 0) _talked.Add(CampIs + value); }
        }
        private const string CampIs = "the camp ";

        /// <summary>How it stands with the guards of the fort (<see cref="Garrison.Kept"/>); empty before he has been there.</summary>
        public string Fort { get => KeptOf(FortIs); set => KeepOf(FortIs, value); }
        private const string FortIs = "the fort ";

        /// <summary>What has become of the man with the sandal (<see cref="Mender.Kept"/>); empty before Ren has met him.</summary>
        public string Daikichi
        {
            get { foreach (string one in _talked) if (one.StartsWith(DaikichiIs)) return one.Substring(DaikichiIs.Length); return ""; }
            set { if (Scene != Scene.Morning) return; _talked.RemoveWhere(one => one.StartsWith(DaikichiIs)); if (value.Length > 0) _talked.Add(DaikichiIs + value); }
        }
        private const string DaikichiIs = "the sandal ";

        /// <summary>How it stands at the toll gate (<see cref="Core.Toll.Kept"/>); empty before he has been there.</summary>
        public string Toll
        {
            get { foreach (string one in _talked) if (one.StartsWith(TollIs)) return one.Substring(TollIs.Length); return ""; }
            set { if (Scene != Scene.Morning) return; _talked.RemoveWhere(one => one.StartsWith(TollIs)); if (value.Length > 0) _talked.Add(TollIs + value); Passed = Core.Toll.PassedIn(value); TollTold = value.Length > 0; }
        }
        private const string TollIs = "the toll ";
        /// <summary>How he got past the toll gate.</summary>
        public Passage Passed { get; private set; }
        /// <summary>He knows what they want there.</summary>
        public bool TollTold { get; private set; }

        public void HealsHorse() { if (Scene == Scene.Morning) _talked.Add(Hoof); }

        /// <summary>A new scene has begun.</summary>
        public event Action<Scene> Began;
        public event Action<Standoff> StandoffChanged;

        /// <summary>The conversation with somebody in this scene has come to its end.</summary>
        public bool HasTalkedWith(string who) => _talked.Contains(who);

        public void Talked(string who)
        {
            if (Scene == Scene.Path) Go(Scene.Village);
            _talked.Add(who);
            if (Scene != Scene.Village) return;
            if (who == "Jinbei") RedCloth = true;
            if (who != "Ume") return;
            if (Errand == Errand.None) Errand = Errand.Gathers;
            else if (Errand == Errand.Carries) { Errand = Errand.Done; _talked.Add(Delivered); }
        }

        /// <summary>He tears out one plant.</summary>
        public void Gathers()
        {
            if (Errand == Errand.Gathers && ++Gathered >= Mugwort) Errand = Errand.Carries;
        }

        /// <summary>True the first time Ren comes to a place on the way.</summary>
        public bool Reaches(string place)
        {
            if (Scene != Scene.Path || !_reached.Add(place)) return false;
            if (place == "Village") Go(Scene.Village);
            return true;
        }

        /// <summary>He stands where the cart stood.</summary>
        /// <returns>True the first time.</returns>
        public bool FindsTracks()
        {
            if (Scene != Scene.BoyGone || OnTheTrack) return false;
            _talked.Add(Tracks);
            return OnTheTrack = true;
        }

        /// <summary>The boy runs to the clearing while Ren is away for Ume: when he has told what he had to tell, or has missed his chance.</summary>
        public bool BoyMayGo => Scene == Scene.Village && Errand != Errand.None && (_talked.Contains("Sota") || Gathered > 0);

        private bool Both => _talked.Contains("Ume") && _talked.Contains("Tetsuzo");

        /// <param name="fromUme">Metres between Ren and Ume, and so on.</param>
        public void Walks(float fromUme, float fromTetsuzo)
        {
            if (Scene == Scene.Village && Both && Errand == Errand.Done && fromUme > OutOfSight && fromTetsuzo > OutOfSight * .6f) Go(Scene.BoyGone);
        }

        /// <summary>He has a bed: both who had something to say to him have said it.</summary>
        public bool MayRest => Scene == Scene.After && Both;

        // ------------------------------------------------ the clearing
        /// <returns>True in the moment when Jubei says once more what he wants: Ren turns his back on him.</returns>
        public bool NearJubei(float distance)
        {
            // Whoever goes there by himself, before anybody has missed the boy, finds them too.
            if (Scene == Scene.Village && Errand == Errand.Done && distance < JubeiSpeaks) Go(Scene.BoyGone);
            if (Scene == Scene.BoyGone && distance < JubeiSpeaks) { Go(Scene.Clearing); Set(Standoff.Speaks); return false; }
            if (Standoff != Standoff.Waits) return false;
            if (distance < JubeiDraws) { Fight(); return false; }
            bool leaves = distance > JubeiLetsGo;
            bool says = leaves && !_left;
            _left = leaves;
            return says;
        }

        /// <summary>Everything has been said between them.</summary>
        public void JubeiHasSpoken() { if (Standoff == Standoff.Speaks) Set(Standoff.Waits); }

        /// <summary>Ren comes close, or attacks before the talk is over. The cloth falls.</summary>
        public void Fight()
        {
            if (Standoff == Standoff.Dead || Standoff == Standoff.Fights || Scene != Scene.Clearing && Scene != Scene.BoyGone) return;
            if (Scene == Scene.BoyGone) Go(Scene.Clearing);
            ClothOn = false;
            Set(Standoff.Fights);
        }

        /// <summary>Ren was beaten, or ran from the fight: Jubei stands there as before.</summary>
        public void FightBrokenOff() { if (Standoff == Standoff.Fights) { _left = true; Set(Standoff.Waits); } }

        public void JubeiDied()
        {
            if (Scene > Scene.Clearing || Standoff == Standoff.Dead) return;
            ClothOn = false;
            Set(Standoff.Dead);
            Go(Scene.Awakening);
        }

        /// <summary>The voice is silent again.</summary>
        public void SwordIsQuiet() { if (Scene == Scene.Awakening) Go(Scene.Freeing); }

        public void TakesToken() { if (Standoff == Standoff.Dead) HasToken = true; }

        /// <summary>Nobody goes on without the token: whoever walks away from it has put it in his sleeve.</summary>
        public void FromToken(float distance) { if (Scene == Scene.Freeing && distance > TokenForgotten) TakesToken(); }

        /// <summary>The cage is open and the boy sent home.</summary>
        public void FreesTheBoy() { if (Scene == Scene.Freeing && HasToken) Go(Scene.After); }

        // ------------------------------------------------ the night
        public void LiesDown()
        {
            if (!MayRest) return;
            Go(Scene.Night);
        }

        public void WakesUp() { if (Scene == Scene.Night) Go(Scene.Morning); }

        private void Go(Scene scene)
        {
            Scene = scene;
            _talked.Clear();
            if (scene > Scene.Clearing) RedCloth = false; // whoever it called has come
            Began?.Invoke(scene);
        }

        private void Set(Standoff standoff)
        {
            Standoff = standoff;
            StandoffChanged?.Invoke(standoff);
        }
    }
}
