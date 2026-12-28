using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>The scenes of the first chapter, in the order in which they come (Docs/Story.md, section 7).</summary>
    public enum Scene { Path, Village, BoyGone, Clearing, Awakening, After, Night, Morning }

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

        private readonly HashSet<string> _talked = new HashSet<string>();
        private readonly HashSet<string> _reached = new HashSet<string>();
        private bool _left;

        /// <summary>Where somebody begins again who left the game in this scene: a duel, a waking sword and a dream are gone through whole or not at all.</summary>
        public static Scene Again(Scene scene) => scene switch { Scene.Clearing => Scene.BoyGone, Scene.Awakening => Scene.BoyGone, Scene.Night => Scene.After, _ => scene };

        public BlackCloth(Scene scene = Scene.Path)
        {
            Scene = scene;
            RedCloth = scene > Scene.Village && scene < Scene.After;
            if (scene > Scene.Awakening) (Standoff, ClothOn, HasToken) = (Standoff.Dead, false, true);
        }

        public Scene Scene { get; private set; }
        public Standoff Standoff { get; private set; }
        /// <summary>The black cloth is still on the sword, and nobody draws it.</summary>
        public bool ClothOn { get; private set; } = true;
        /// <summary>Jinbei has hung out the red cloth: somebody has come.</summary>
        public bool RedCloth { get; private set; }
        public bool HasToken { get; private set; }

        /// <summary>A new scene has begun.</summary>
        public event Action<Scene> Began;
        public event Action<Standoff> StandoffChanged;

        /// <summary>The conversation with somebody in this scene has come to its end.</summary>
        public bool HasTalkedWith(string who) => _talked.Contains(who);

        public void Talked(string who)
        {
            if (Scene == Scene.Path) Go(Scene.Village);
            _talked.Add(who);
            if (Scene == Scene.Village && who == "Jinbei") RedCloth = true;
        }

        /// <summary>True the first time Ren comes to a place on the way.</summary>
        public bool Reaches(string place)
        {
            if (Scene != Scene.Path || !_reached.Add(place)) return false;
            if (place == "Village") Go(Scene.Village);
            return true;
        }

        /// <summary>Everything is said that must be said before the boy goes to the clearing.</summary>
        public bool BoyMayGo => Scene == Scene.Village && Both;

        private bool Both => _talked.Contains("Ume") && _talked.Contains("Tetsuzo");

        /// <param name="fromUme">Metres between Ren and Ume, and so on.</param>
        public void Walks(float fromUme, float fromTetsuzo)
        {
            if (Scene == Scene.Village && Both && fromUme > OutOfSight && fromTetsuzo > OutOfSight * .6f) Go(Scene.BoyGone);
        }

        /// <summary>He has a bed: both who had something to say to him have said it.</summary>
        public bool MayRest => Scene == Scene.After && Both;

        // ------------------------------------------------ the clearing
        /// <returns>True in the moment when Jubei says once more what he wants: Ren turns his back on him.</returns>
        public bool NearJubei(float distance)
        {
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
        public void SwordIsQuiet() { if (Scene == Scene.Awakening) Go(Scene.After); }

        public void TakesToken() { if (Standoff == Standoff.Dead) HasToken = true; }

        /// <summary>Nobody goes on without the token: whoever walks away from it has put it in his sleeve.</summary>
        public void FromToken(float distance) { if (Scene == Scene.After && distance > TokenForgotten) TakesToken(); }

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
