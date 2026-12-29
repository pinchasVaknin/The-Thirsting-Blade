using System;
using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// "-campcheck folder": goes to the camp of the bandits by the path, is told to go away, and goes. FAILED must be 0 in camp.txt.
    /// With "-enters" he goes on and fights them; "-spoils" they are out, and he ties one, searches him, takes bow and arrows and opens the chest; "-sneaks" he comes stooped through the wood, takes the arrows unseen and strikes the archer from behind; "-passes" he runs by on the road;
    /// "-beaten" he loses; "-left" he comes back on another day. They can all run at the same time. "-asplayed" measures the frames. Without a folder it begins on the road before it, to be played.
    /// </summary>
    [DefaultExecutionOrder(400)] // after the bodies and the camera
    public sealed class CampWatch : Watching
    {
        [SerializeField] private BanditCamp camp;

        protected override string Called => "-campcheck";
        protected override string Report => "camp.txt";

        private static Vector3 At(float right, float ahead) => BanditCamp.At(new Vector2(right, ahead));
        private Vector2 Here => BanditCamp.Seen(Self.transform.position);
        private string _heard = "";

        protected override void Begins(bool played)
        {
            (Vector3 at, Quaternion way) = BanditCamp.OnTheRoad(CedarRoad.Camp.Along - (played || Asked("-asplayed") ? 80f : 45f));
            at.y = 60f;
            player.transform.SetPositionAndRotation(at, way);
            FindFirstObjectByType<GameSession>().WakeAt(at, way);
        }

        protected override void Update()
        {
            base.Update();
            float took = Time.unscaledDeltaTime * 1000f;
            if (AsPlayed && Self != null && took > 25f) Say($"{Time.unscaledTime:0.0} s: {took:0} ms, Ren {Here}, ready {camp.Ready}, fights {camp.Fights}");
            if (Self != null && hud.Speech.Length > 0 && hud.Speech != _heard) Say($"[{_heard = hud.Speech}] Ren {Here}, noticed {camp.Aware(0):0.0} {camp.Aware(1):0.0} {camp.Aware(2):0.0}");
        }

        protected override IEnumerator Watch()
        {
            for (float t = 0f; !camp.Ready && t < 30f; t += Step) yield return null;
            if (!Check(camp.Ready, "the camp and its men are there")) yield break;
            yield return Pass(1f);
            if (Asked("-enters")) yield return Enters();
            else if (Asked("-spoils")) yield return Spoils();
            else if (Asked("-sneaks")) yield return Sneaks();
            else if (Asked("-passes")) yield return Passes();
            else if (Asked("-beaten")) yield return Beaten();
            else if (Asked("-left")) yield return Left();
            else yield return GoesAway();
        }

        private IEnumerator Until(Func<bool> there, float most) { for (float t = 0f; !there() && t < most; t += AsPlayed ? Time.deltaTime : Step) yield return null; }
        private void Look(string name, Vector2 from, float high, Vector2 at, float looks, float angle) => Snap(name, At(from.x, from.y) + Vector3.up * high, At(at.x, at.y) + Vector3.up * looks, angle);
        private void Portrait(string name, Bandit one, float side = .7f, float far = 2.4f, float looks = 1f) => Snap(name, one.transform.position + one.transform.rotation * new Vector3(side, 1.5f, far), one.transform.position + Vector3.up * looks, 45f);

        // ------------------------------------------------ the place
        private IEnumerator Comes(bool pictures)
        {
            Put(At(0f, 31f), At(0f, 0f));
            yield return Pass(1.5f);
            Check(camp.Cook.Body.Seated >= 1f && camp.Archer.transform.position.y > At(BanditCamp.Post.x, BanditCamp.Post.y).y + BanditCamp.High - .1f, "one sits, the archer stands up on the post");
            Check(!camp.Fights && camp.Men.Bow.gameObject.activeSelf, "nobody knows of him, the archer has his bow");
            if (!pictures) yield break;
            Shoot("comes");
            Look("from_the_path", new Vector2(-1f, 17f), 2.0f, new Vector2(.5f, 0f), 1f, 60f);
            Look("from_above", new Vector2(-14f, -16f), 13f, new Vector2(0f, 0f), 0f, 60f);
            Look("the_fire", new Vector2(-3.4f, 3.2f), 1.7f, new Vector2(.5f, -1f), .6f, 55f);
            Look("the_post", new Vector2(3.6f, .4f), 1.8f, BanditCamp.Post, 1.5f, 58f);
            Look("the_post_ahead", new Vector2(6.0f, 11.2f), 1.7f, BanditCamp.Post, 1.7f, 58f);
            Look("the_rice", new Vector2(-4.6f, .4f), 1.6f, BanditCamp.Rice, .5f, 52f);
            Look("the_beds", new Vector2(.4f, -3.6f), 1.8f, new Vector2(.4f, -9.4f), .7f, 72f);
            Look("the_chest", new Vector2(5.6f, 3.4f), 1.3f, BanditCamp.Chest, .3f, 45f);
            Portrait("the_cook", camp.Cook, .6f, 1.9f, .7f);
            Portrait("the_guard", camp.Guard);
            Portrait("the_archer", camp.Archer);
        }

        private IEnumerator GoesAway()
        {
            if (AsPlayed) { for (float along = CedarRoad.Camp.Along - 74f; along < CedarRoad.Camp.Along - 4f; along += 6f) yield return GoesTo(BanditCamp.OnTheRoad(along).At, true, null, 8f, 1f); yield return GoesTo(At(0f, 30f), false, null, 20f, 2f); yield return Pass(2f); }
            else yield return Comes(true);
            yield return GoesTo(At(0f, 8f), false, () => camp.Camp.Warned, 25f);
            Vector2 at = Here;
            Check(camp.Camp.Warned && !camp.Fights, $"he is told to go away, {at.magnitude:0.0} m from the middle: {hud.Speech}");
            Shoot("told");
            yield return Pass(1.2f);
            yield return GoesTo(At(0f, 34f), false, () => !camp.Camp.Warned, 25f);
            Check(!camp.Fights && !camp.Camp.Warned, "he goes, and nobody follows him: " + hud.Speech);
            if (AsPlayed) yield break;
            yield return Pass(5f);
            yield return GoesTo(At(0f, 34f), false, null, 5f, 1f);
            Check(!camp.Fights && Self.Target == null, "it is quiet again");
            // The one who goes his round comes back to where he began.
            var been = new System.Collections.Generic.HashSet<int>();
            for (float t = 0f; t < 45f; t += Step)
            {
                Vector2 he = BanditCamp.Seen(camp.Guard.transform.position);
                if ((he - new Vector2(-1.2f, 10.2f)).magnitude < .6f) been.Add(0);
                if ((he - new Vector2(-6.6f, -2.6f)).magnitude < .6f) been.Add(1);
                yield return null;
            }
            Check(been.Count == 2, "the younger one goes his round");
        }

        private IEnumerator Passes()
        {
            (Vector3 from, Quaternion way) = BanditCamp.OnTheRoad(CedarRoad.Camp.Along - 42f);
            Put(from, from + way * Vector3.forward);
            yield return Pass(1f);
            float most = 0f;
            for (float along = CedarRoad.Camp.Along - 38f; along < CedarRoad.Camp.Along + 45f; along += 6f)
                yield return GoesTo(BanditCamp.OnTheRoad(along).At, true, () => { for (int i = 0; i < 3; i++) most = Mathf.Max(most, camp.Aware(i)); return false; }, 8f, .8f);
            Check(most < 1f && !camp.Fights && _heard.Length == 0, $"he runs by on the road and nobody cares, noticed {most:0.00}");
        }

        // ------------------------------------------------ by force
        private IEnumerator Enters()
        {
            yield return Comes(false);
            yield return GoesTo(At(0f, 4f), false, () => camp.Fights, 40f);
            Check(camp.Fights, $"he goes on and they attack, {Here.magnitude:0.0} m from the middle: {hud.Speech}");
            Shoot("attack");
            yield return Until(() => camp.Men.Band.Leader == LeaderOrder.Shoots && Self.Target != null, 3f);
            Check(camp.Men.Band.Leader == LeaderOrder.Shoots, "the archer shoots at once");
            int arrows = 0;
            Action<Combatant, bool> ended = (who, aside) => arrows++;
            Arrow.Ended += ended;
            bool stood = false;
            for (float t = 0f; t < 16f && (arrows < 2 || t < 6f); t += Step)
            {
                Self.Fighter.Health.Restore(200f);
                stood |= camp.Cook.Body.Seated <= 0f && camp.Cook.Self.DistanceTo(Self) < 4f;
                if (Mathf.Abs(t % 1.5f) < Step) Shoot("fight");
                yield return null;
            }
            Arrow.Ended -= ended;
            Check(arrows > 0, $"{arrows} arrows from the post");
            Check(stood, "the one at the fire has got up and come");
            Portrait("the_archer_shoots", camp.Archer, 1.4f, 2.6f, .9f);
            foreach (Bandit one in new[] { camp.Cook, camp.Guard })
            {
                for (int i = 0; i < 12 && !one.Self.Fighter.IsOut; i++) one.Self.Fighter.Pierce(20f, BodyZone.Torso);
                yield return Pass(.7f);
            }
            Vector3 foot = At(BanditCamp.Post.x, BanditCamp.Post.y - BanditCamp.Foot);
            float jump = 0f, was = camp.Archer.transform.position.y;
            Put(At(5f, -2.5f), camp.Archer.transform.position);
            for (float t = 0f; t < 14f && (camp.Archer.transform.position.y > foot.y + .15f || !camp.Archer.Self.BladeReady); t += Step)
            {
                Self.Fighter.Health.Restore(200f);
                float now = camp.Archer.transform.position.y;
                (jump, was) = (Mathf.Max(jump, was - now), now);
                if (t > 2f && Mathf.Abs(t % .6f) < Step) Look("comes_down", new Vector2(4.4f, 1.2f), 1.6f, new Vector2(8.2f, 2.8f), 1.3f, 52f);
                yield return null;
            }
            Check(camp.Archer.transform.position.y < foot.y + .3f && camp.Archer.Self.SwordDrawn, $"he comes down the steps with his sword, {jump * 60f:0.0} m in a second at most");
            for (int i = 0; i < 12 && !camp.Archer.Self.Fighter.IsOut; i++) camp.Archer.Self.Fighter.Pierce(20f, BodyZone.Torso);
            yield return Until(() => Array.TrueForAll(camp.Men.Men, m => m.Lies), 12f);
            Check(camp.Camp.IsOver && camp.Men.IsOver, "it is over: " + camp.Camp.Kept);
        }

        private IEnumerator Spoils()
        {
            Put(At(0f, 12f), At(0f, 0f));
            yield return Until(() => camp.Fights, 6f);
            Check(camp.Fights, "they attack");
            foreach (Bandit one in camp.Men.Men)
                for (int i = 0; i < 12 && !one.Self.Fighter.IsOut; i++) { Self.Fighter.Health.Restore(200f); one.Self.Fighter.Pierce(20f, BodyZone.Torso); yield return null; }
            yield return Until(() => Array.TrueForAll(camp.Men.Men, m => m.Lies), 12f);
            Check(camp.Archer.transform.position.y > At(BanditCamp.Post.x, BanditCamp.Post.y).y + 1f, "the archer lies up on the post");
            yield return Ties(camp.Guard);
            yield return Takes("arrows");
            yield return Opens();
            Check(camp.Camp.Kept.EndsWith(":1") && camp.Camp.Kept.Contains("T"), "remembered: " + camp.Camp.Kept);
        }

        private IEnumerator Ties(Bandit one)
        {
            Put(one.transform.position + one.transform.right * .95f, one.transform.position);
            yield return Until(() => talk.Aside.Contains("Tie him to the watch post"), 6f);
            Check(talk.Aside.Contains("Tie him to the watch post"), "offered: " + talk.Aside);
            yield return Press(new PlayerIntent { Talk = true });
            yield return Until(() => one.Tied && !player.Works && !player.Labours, 45f);
            Check(one.Tied, "he is tied");
            Snap("tied", one.transform.position + one.transform.rotation * new Vector3(1.1f, 1.3f, 2.3f), one.transform.position + Vector3.up * .6f, 50f);
            yield return Until(() => talk.Aside.Contains("Search"), 5f);
            int had = player.Pack.Coins;
            yield return Press(new PlayerIntent { Talk = true });
            yield return Until(() => one.Searched && !player.PicksUp, 9f);
            yield return Pass(1f);
            Check(player.Pack.Coins - had == 13, $"and searched: {player.Pack.Coins - had} mon");
        }

        private IEnumerator Takes(string what)
        {
            Vector3 bow = camp.Men.Bow.Place;
            // On the side of it where nobody lies.
            Vector3 best = bow;
            for (int i = 0; i < 16; i++)
            {
                Vector3 at = bow + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * .55f;
                if (FromMen(at) > FromMen(best) && Mathf.Abs(BanditCamp.Seen(at).x - BanditCamp.Post.x) < .8f == Mathf.Abs(BanditCamp.Seen(bow).x - BanditCamp.Post.x) < .8f) best = at;
            }
            Put(best, bow);
            if (bow.y > At(BanditCamp.Post.x, BanditCamp.Post.y).y + 1f) // up on the post
                Self.Motor.Teleport(new Vector3(best.x, bow.y + .05f, best.z), Quaternion.LookRotation(Vector3.ProjectOnPlane(bow - best, Vector3.up)));
            yield return Until(() => talk.Aside.Contains("bow"), 6f);
            Check(talk.Aside.Contains("bow"), "offered: " + talk.Aside);
            yield return Press(new PlayerIntent { Talk = true });
            yield return Until(() => camp.Men.BowTaken && !player.PicksUp, 9f);
            Check(player.Pack.Bow && player.Pack.Arrows == 6, $"the bow and {player.Pack.Arrows} {what}");
            yield return Pass(1f);
        }

        private float FromMen(Vector3 at) { float least = 99f; foreach (Bandit one in camp.Men.Men) least = Mathf.Min(least, Flat(one.Place - at)); return least; }

        // ------------------------------------------------ the chest
        private IEnumerator Opens()
        {
            int had = player.Pack.Arrows;
            yield return Until(() => talk.Aside.Contains("chest"), 6f);
            if (!talk.Aside.Contains("chest")) { Put(At(BanditCamp.Chest.x - 1.0f, BanditCamp.Chest.y), At(BanditCamp.Chest.x, BanditCamp.Chest.y)); yield return Until(() => talk.Aside.Contains("chest"), 6f); }
            Check(talk.Aside.Contains("chest"), "offered: " + talk.Aside);
            yield return Press(new PlayerIntent { Talk = true });
            yield return Until(() => player.Works, 3f);
            for (int i = 0; player.Works && i < 30; i++)
            {
                if (i < 10) Look("chest", new Vector2(4.9f, 2.6f), 1.2f, new Vector2(BanditCamp.Chest.x - .4f, BanditCamp.Chest.y), .5f, 50f);
                yield return Pass(.5f);
            }
            Check(player.Pack.Arrows - had == 12 && player.Pack.HasEmptied(Hoard.Bandits.Place), $"{player.Pack.Arrows - had} arrows out of the chest");
            Shoot("found");
        }

        // ------------------------------------------------ unseen
        private IEnumerator Sneaks()
        {
            yield return Comes(false);
            Put(At(17f, -10f), At(8f, 0f));
            yield return Pass(1f);
            yield return Press(new PlayerIntent { Stoop = true });
            Check(player.Stoops, "he goes stooped");
            float most = 0f;
            bool Noticed() { for (int i = 0; i < 3; i++) most = Mathf.Max(most, camp.Aware(i)); return camp.Fights; }
            yield return GoesTo(At(11.2f, -3f), false, Noticed, 30f, .4f);
            Shoot("behind_them");
            yield return GoesTo(At(7.2f, .2f), false, Noticed, 20f, .4f);
            yield return GoesTo(At(BanditCamp.Chest.x - 1.0f, BanditCamp.Chest.y), false, Noticed, 20f, .25f);
            Check(!camp.Fights && !camp.Camp.Warned && most < 1f, $"he is at the chest and nobody knows, noticed {most:0.00}");
            yield return Opens();
            Check(!camp.Fights, "nobody has heard the lid");
            // To the steps, up, and one cut from behind.
            if (!player.Stoops) yield return Press(new PlayerIntent { Stoop = true });
            Vector2 steps = BanditCamp.Post - new Vector2(0f, BanditCamp.Foot + .3f);
            yield return GoesTo(At(steps.x - 1.6f, steps.y + .8f), false, Noticed, 15f, .3f);
            yield return GoesTo(At(steps.x, steps.y), false, Noticed, 15f, .15f);
            yield return Press(new PlayerIntent { ToggleSword = true });
            yield return Pass(2.2f);
            yield return GoesTo(At(BanditCamp.Post.x, BanditCamp.Post.y - 1.0f), false, Noticed, 15f, .12f);
            Shoot("on_the_steps");
            Look("behind_him", new Vector2(4.8f, .8f), 2.0f, new Vector2(BanditCamp.Post.x, BanditCamp.Post.y - .5f), 2.0f, 50f);
            Check(!camp.Fights && Self.transform.position.y > At(BanditCamp.Post.x, BanditCamp.Post.y).y + 1.1f, $"he stands behind him on the post, noticed {most:0.00}");
            for (float t = 0f; t < 6f && !camp.Archer.Self.Fighter.IsOut && !camp.Fights; t += Step)
            {
                Vector3 to = camp.Archer.transform.position - Self.transform.position;
                Next = new PlayerIntent { Grip = true, Move = Flat(to) > 1.0f ? Toward(to) * .5f : Vector2.zero, Look = new Vector2(t % .8f < .4f ? 2.4f : -2.4f, .2f) };
                if (t > 2f && Mathf.Abs(t % 1.2f) < Step) Next = new PlayerIntent { Thrust = true };
                yield return null;
            }
            Next = default;
            Check(camp.Archer.Self.Fighter.IsBeaten, $"one cut and he is out ({camp.Archer.Self.Fighter.State})");
            yield return Pass(3f);
            Check(!camp.Fights, "the two at the fire have heard nothing");
            Look("he_lies", new Vector2(5.0f, 1.6f), 3.0f, BanditCamp.Post, 1.5f, 50f);
            Shoot("he_lies_there");
            Check(camp.Archer.Lies && camp.Archer.transform.position.y > At(BanditCamp.Post.x, BanditCamp.Post.y).y + 1f, "he lies up on the post");
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        // ------------------------------------------------ he loses, and another day
        private IEnumerator Beaten()
        {
            yield return Comes(false);
            Put(At(0f, 12f), At(0f, 0f));
            yield return Until(() => camp.Fights, 6f);
            Check(camp.Fights, "they attack");
            yield return Pass(2.5f);
            for (int i = 0; i < 60 && !Self.Fighter.IsDead; i++) Self.Fighter.Pierce(30f, BodyZone.Torso);
            yield return Until(() => !Self.Fighter.IsDead, 25f);
            yield return Pass(2f);
            Check(!Self.Fighter.IsDead && Here.magnitude > 30f, $"he wakes up on the road, {Here.magnitude:0} m from the camp");
            Check(!camp.Fights && camp.Cook.Body.Seated >= 1f, "they sit and stand as before");
            Look("as_before", new Vector2(-1f, 17f), 2.4f, new Vector2(.5f, 0f), 1f, 60f);
            Put(At(0f, 24f), At(0f, 0f));
            yield return GoesTo(At(0f, 4f), false, () => camp.Fights, 30f);
            Check(camp.Fights, "and attack again");
        }

        private IEnumerator Left()
        {
            Put(At(0f, 9f), At(0f, 0f));
            yield return Pass(2.5f);
            Check(camp.Camp.IsOver && !camp.Fights && Self.Target == null, "it was over on another day: " + camp.Camp.Kept);
            Check(camp.Cook.Tied && camp.Guard.Lies && camp.Archer.Self.Fighter.IsDead, "one tied, one lies there, one dead");
            Shoot("left");
            Look("left_above", new Vector2(-6f, 11f), 5f, new Vector2(3f, 2f), 0f, 60f);
        }
    }
}
