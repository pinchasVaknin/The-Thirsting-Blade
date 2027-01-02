using System;
using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// "-bearcheck folder": comes along the road, finds the hunter under the bear, steps in, is struck, guards, kills it, is thanked, and the hunter goes home. FAILED must be 0 in bear.txt.
    /// "-lost" he only looks on; "-left" he comes back on another day; "-wolves" the wolves further up. They can run at the same time. "-asplayed" measures the frames.
    /// Without a folder it begins on the road before the hunter (with "-wolves": before the wolves), to be played.
    /// </summary>
    [DefaultExecutionOrder(400)] // after the bodies and the camera
    public sealed class BearWatch : Watching
    {
        [SerializeField] private BearAttack bear;
        [SerializeField] private WolvesOfTheRoad wolves;
        [SerializeField] private LastServices services;
        [SerializeField] private Flaying flaying;

        private int _blocked, _hurt, _cut;
        private bool _guards;
        private BeastFighter _against, _only;
        private bool _joined;
        private string _heard = "";

        protected override string Called => "-bearcheck";
        protected override string Report => "bear.txt";

        protected override void Begins(bool played)
        {
            (Vector3 at, Quaternion way) = BanditCamp.OnTheRoad((Asked("-wolves") ? CedarRoad.Wolves.Along - 85f : CedarRoad.Hunter.Along));
            at.y = 60f;
            player.transform.SetPositionAndRotation(at, way);
            FindFirstObjectByType<GameSession>().WakeAt(at, way);
            if (played) player.Pack.Takes(Goods.OldKnife);
        }

        protected override void Update()
        {
            base.Update();
            if (Self == null) return;
            if (hud.Speech.Length > 0 && hud.Speech != _heard) Say($"[{_heard = hud.Speech}]");
            if (_guards && _against != null) Self.Fighter.RaiseGuard(BladeLines.GuardAgainst(_against.Self.Fighter.Line));
        }

        private void OnContact(Combatant from, Combatant to, StrikeOutcome outcome, Vector3 point)
        {
            if (_only != null && from != _only.Self && to != _only.Self) { Check(false, "somebody else is in this fight: " + from.name); return; }
            if (to == Self) { if (outcome == StrikeOutcome.Hit || outcome == StrikeOutcome.Decisive) _hurt++; else if (outcome != StrikeOutcome.Evaded) _blocked++; }
            else if (from == Self) _cut++;
            Say($"{Time.time:0.0} s: {(from == Self ? "Ren" : from.name)} on {(to == Self ? "Ren" : to.name)}: {outcome}, left {to.Fighter.Health.Current:0}");
        }

        protected override IEnumerator Watch()
        {
            Combatant.BladeContact += OnContact;
            bool pack = Asked("-wolves");
            for (float t = 0f; !(pack ? wolves.Ready : bear.Ready) && t < 30f; t += Time.deltaTime) yield return null;
            if (!Check(pack ? wolves.Ready : bear.Ready, "they are there")) yield break;
            if (!pack) _only = bear.Bear;
            yield return Pass(1f);
            if (pack && Asked("-rides")) yield return Rides();
            else if (pack) yield return Wolves();
            else if (Asked("-lost")) yield return Lost();
            else if (Asked("-left")) yield return Left();
            else yield return Saves();
            Combatant.BladeContact -= OnContact;
        }

        private IEnumerator Until(Func<bool> there, float most) { for (float t = 0f; !there() && t < most; t += Time.deltaTime) yield return null; }
        private void Portrait(string name, Transform of, float side, float far, float high = 1.3f, float looks = .6f) => Snap(name, of.position + of.rotation * new Vector3(side, high, far), of.position + Vector3.up * looks, 50f);

        private IEnumerator Comes()
        {
            Check(bear.Hunt.Stage == HuntStage.Before, "nothing has happened before he comes");
            // As a player would: from the road to the hut, round it, and along the tracks.
            Vector3 At(float x, float z) => TollGate.Earth(new Vector3(x, 0f, z));
            (float bx, float bz) = CedarRoad.OnTracks(0f);
            Put(At(CedarRoad.Hunter.X - 9f, CedarRoad.Hunter.Z), At(CedarRoad.Hunter.X, CedarRoad.Hunter.Z));
            yield return Pass(1f);
            yield return GoesTo(At(CedarRoad.Hunter.X - 3f, CedarRoad.Hunter.Z), false, () => _heard == HuntWords.Traces[0], 8f);
            Check(_heard == HuntWords.Traces[0] && bear.Hunt.Stage == HuntStage.Before, "the hut is empty, and nothing is heard there");
            Shoot("the_empty_hut");
            Put(At(bx - 1.5f, bz + 4f), At(bx, bz));
            yield return GoesTo(At(bx, bz), false, () => _heard == HuntWords.Traces[1], 8f);
            Check(_heard == HuntWords.Traces[1], "he finds the tracks behind it");
            yield return Pass(.4f);
            (float tx, float tz) = CedarRoad.OnTracks(.07f);
            Snap("tracks_begin", At(bx, bz) + Vector3.up * 1.6f, At(tx, tz), 55f);
            for (float part = .1f; part < .99f && bear.Hunt.Stage == HuntStage.Before; part += .06f)
            {
                (float x, float z) = CedarRoad.OnTracks(part);
                yield return GoesTo(At(x, z), true, () => bear.Hunt.Stage != HuntStage.Before || Vector3.Distance(Self.transform.position, At(x, z)) < 1.5f, 12f);
                if (part < CedarRoad.BearFollows || _joined) continue;
                _joined = true;
                Check(_heard == HuntWords.Traces[2], "and those of the bear");
                (float ax, float az) = CedarRoad.OnTracks(CedarRoad.BearFollows + .01f);
                (float cx, float cz) = CedarRoad.OnTracks(CedarRoad.BearFollows + .05f);
                Snap("tracks_of_the_bear", At(ax, az) + Vector3.up * 1.6f, At(cx, cz), 55f);
                Shoot("on_the_tracks");
            }
            yield return Pass(2.6f);
            Check(bear.Hunt.Stage == HuntStage.Fights && _heard == HuntWords.CallsOut, "he sees it and hears him");
            Shoot("he_sees_them");
            Portrait("rears_up", bear.Hunter.transform, 3.4f, -1.2f, 1.6f, .9f);
            Portrait("the_hunter", bear.Hunter.transform, 1.6f, 1.7f, 1.1f, .4f);
        }

        /// <summary>Goes at it and cuts, whatever comes; the tool gives him back what he loses.</summary>
        private IEnumerator Kills(BeastFighter one, float most)
        {
            _against = one;
            _hurt = _blocked = 0;
            int n = 0, tried = one.Attacked;
            for (float t = 0f; !one.IsDead && t < most; t += Time.deltaTime)
            {
                Self.Fighter.Health.Restore(100f);
                Vector3 to = one.transform.position - Self.transform.position;
                Next = new PlayerIntent { Move = Self.DistanceTo(one.Self) > (one == bear.Bear ? 1.9f : 1.5f) ? Toward(to) : Vector2.zero };
                Self.SwordDrawn = true;
                if (Self.BladeReady && Self.Fighter.CanAct && Self.DistanceTo(one.Self) < (one == bear.Bear ? 2.4f : 1.9f)) Self.Fighter.TryStrike(++n % 3 == 0 ? BladeLine.Overhead : n % 3 == 1 ? BladeLine.Right : BladeLine.Left);
                yield return null;
            }
            Next = default;
            if (one == bear.Bear) Check(_hurt + _blocked > 0, $"it strikes back: {_hurt} wounds, {_blocked} stopped, {one.Attacked - tried} tries");
            Say($"{n} cuts tried, {_cut} touched it");
        }

        /// <summary>He goes to it, is offered to shut its eyes, and does.</summary>
        private IEnumerator Shuts(BeastFighter one, string name)
        {
            Transform hand = Bones.GetBoneTransform(HumanBodyBones.RightMiddleProximal), wrist = Bones.GetBoneTransform(HumanBodyBones.RightHand); // the palm lies between them
            yield return Pass(2f);
            Check(services.Now == null, "nothing begins by itself");
            yield return GoesTo(one.transform.position, false, () => talk.Aside == HuntWords.ShutsEyes, 25f, .8f);
            yield return Until(() => talk.Aside == HuntWords.ShutsEyes, 6f);
            Check(talk.Aside == HuntWords.ShutsEyes, "it is offered: " + talk.Aside);
            yield return Press(new PlayerIntent { Talk = true });
            yield return Until(() => services.Now != null && services.Now.Progress > 0f, 12f);
            if (!Check(services.Now != null, "he goes to it")) yield break;
            float nearest = 9f;
            Vector3 off = default;
            float[] looks = { .12f, .30f, .37f, .46f, .62f, .77f, .9f };
            for (int i = 0; services.Now != null && services.Now.Progress < 1f;)
            {
                float p = services.Now.Progress;
                if (p > LastService.Lays && p < LastService.Leaves) { Vector3 to = (hand.position + wrist.position) * .5f - one.Eye; if (to.magnitude < nearest) (nearest, off) = (to.magnitude, Self.transform.InverseTransformDirection(to) * 100f); }
                if (i < looks.Length && p > looks[i]) { Shoot($"eyes_{name}"); if (i == 2 || i == 4) Snap($"eyes_{name}_near", one.Eye + one.transform.forward * .9f + Vector3.up * .45f, one.Eye + Vector3.up * .08f, 42f); i++; }
                yield return null;
            }
            Check(one.HasEyesShut && nearest < .09f, $"its eyes are shut, the hand was {nearest * 100f:0} cm from the eye {off}");
            yield return Pass(1f);
            Snap($"shut_{name}", one.Eye + one.transform.forward * .35f + Vector3.up * .7f, one.Eye, 35f);
            Check(!player.Labours && Body.Bends == null, "and he stands again");
        }

        /// <summary>The same key goes on: he kneels behind it, cuts, and has the pelt.</summary>
        private IEnumerator Skins(BeastFighter one, string name, bool good)
        {
            bool isBear = one.Body.Kind == BeastKind.Bear;
            Goods pelt = isBear ? Goods.BearPelt : Goods.WolfPelt, torn = isBear ? Goods.TornBearPelt : Goods.TornWolfPelt;
            int pelts = player.Pack.Of(pelt), tears = player.Pack.Of(torn), fangs = player.Pack.Of(Goods.Fang), meat = player.Pack.Of(Goods.Meat);
            yield return GoesTo(one.transform.position, false, () => talk.Aside == HuntWords.TakesPelt, 30f, .8f);
            yield return Until(() => talk.Aside == HuntWords.TakesPelt, 5f);
            if (!Check(talk.Aside == HuntWords.TakesPelt, "with a knife the pelt is offered: " + talk.Aside)) yield break;
            // Left at the beginning, nothing has happened.
            yield return Press(new PlayerIntent { Talk = true });
            yield return Until(() => flaying.Progress > .2f, 12f);
            yield return Press(new PlayerIntent { Move = Vector2.down });
            yield return Pass(1.2f);
            Check(!flaying.Going && !one.IsFlayed && player.Pack.Of(pelt) == pelts && flaying.Knife == null, "who moves leaves it as it was");
            yield return GoesTo(one.transform.position, false, () => talk.Aside == HuntWords.TakesPelt, 12f, .8f);
            yield return Until(() => talk.Aside == HuntWords.TakesPelt, 5f);
            yield return Press(new PlayerIntent { Talk = true });
            yield return Until(() => flaying.Progress > 0f, 12f);
            if (!Check(flaying.Going, "he kneels down behind it")) yield break;
            float[] looks = { .10f, .22f, .28f, .34f, .40f, .60f, .68f, .80f, .93f };
            float darkest = 0f;
            for (int i = 0; flaying.Going;)
            {
                float p = flaying.Progress;
                if (hud.IsDark) darkest = 1f;
                if (i < looks.Length && p > looks[i])
                {
                    Shoot($"skins_{name}");
                    if (i is 1 or 3 or 5 or 6) Snap($"skins_{name}_near", Self.transform.position + Self.transform.rotation * new Vector3(1.0f, 1.05f, .95f), Self.transform.position + Self.transform.rotation * new Vector3(0f, .42f, .34f), 42f);
                    i++;
                }
                yield return null;
            }
            Spoils all = Spoils.Of(one.Body.Kind, good);
            Check(darkest > 0f && one.IsFlayed, "it is done in the dark");
            Check(player.Pack.Of(pelt) == pelts + 1 && player.Pack.Of(torn) == tears + (good ? 0 : 1) && player.Pack.Of(Goods.Fang) == fangs + all.Fangs && player.Pack.Of(Goods.Meat) == meat + all.Meat, $"he has a {(good ? "whole" : "torn")} pelt, {all.Fangs} fangs, {all.Meat} meat");
            yield return Pass(1.4f);
            Shoot($"has_{name}");
            Snap($"flayed_{name}", one.Flank - one.Spine * 1.7f + Vector3.up * 1.4f, one.Flank, 50f);
            Check(hud.IsClear && flaying.Pelt == null && !player.Works && Camera.main.fieldOfView > 45f, "all is as before");
            Check(talk.Aside != HuntWords.TakesPelt, "only once");
        }

        private IEnumerator Saves()
        {
            yield return Comes();
            yield return GoesTo(BearAttack.Place, true, () => bear.Hunt.OnRen, 12f);
            Check(bear.Hunt.OnRen && bear.Hunt.Stage == HuntStage.Fights, "it leaves the hunter for him");
            yield return Pass(1.4f);
            Shoot("turns_on_him");
            float whole = Self.Fighter.Health.Current;
            for (float t = 0f; _hurt == 0 && t < 25f; t += Time.deltaTime) { if (bear.Bear.Self.Fighter.State == CombatState.Strike) Shoot("strikes"); yield return null; }
            Check(_hurt > 0 && Self.Fighter.Health.Current < whole, "its paw finds him where he stands");
            Self.SwordDrawn = true;
            Self.Fighter.Health.Restore(100f);
            yield return Until(() => Self.BladeReady, 3f);
            (_against, _guards) = (bear.Bear, true);
            for (float t = 0f; _blocked == 0 && t < 25f; t += Time.deltaTime) { Self.Fighter.Health.Restore(100f); yield return null; }
            _guards = false;
            Check(_blocked > 0, "a guard on the right side stops it");
            yield return Kills(bear.Bear, 90f);
            Check(bear.Bear.IsDead && bear.Hunt.Kept == "SD", "it is dead and he lives: " + bear.Hunt.Kept);
            yield return Shuts(bear.Bear, "bear");
            Portrait("lies_dead", bear.Bear.transform, 2.2f, 1.6f, 1.5f, .3f);
            Portrait("gets_up", bear.Hunter.transform, .8f, 2.6f, 1.5f, 1f);
            Check(bear.Hunter.HasMuchToSay && bear.Hunter.CanTalk, "he wants to say something");
            Put(bear.Hunter.transform.position + bear.Hunter.transform.right * 1.3f, bear.Hunter.transform.position);
            yield return Pass(1f);
            yield return Press(new PlayerIntent { Talk = true });
            for (int i = 0; bear.Hunter.HasMuchToSay && i < 30; i++) { yield return Pass(1.2f); if (i == 2) Shoot("thanks"); yield return Press(new PlayerIntent { Talk = true }); }
            Check(!bear.Hunter.HasMuchToSay, "all is said");
            yield return Until(() => player.Pack.Of(Goods.HunterKnife) > 0, 8f);
            yield return Pass(.6f);
            Check(player.Pack.Of(Goods.HunterKnife) == 1, "and he has given him his knife");
            Shoot("the_knife");
            Vector3 was = bear.Hunter.transform.position;
            yield return Until(() => Vector3.Distance(was, bear.Hunter.transform.position) > 9f, 30f);
            Check(bear.Hunter.Spot.Called == "bench" && Vector3.Distance(was, bear.Hunter.transform.position) > 9f, $"he goes home, {Vector3.Distance(was, bear.Hunter.transform.position):0} m so far");
            yield return Skins(bear.Bear, "bear", true);
        }

        private IEnumerator Lost()
        {
            yield return Comes();
            yield return Until(() => bear.Hunt.Stage == HuntStage.Lost, BearHunt.Lives + 2f);
            Check(bear.Hunt.Kept == "L", "nobody helped him: " + bear.Hunt.Kept);
            yield return Pass(.6f);
            Portrait("the_blow", bear.Hunter.transform, 3.4f, -.6f, 1.6f, .6f);
            yield return Pass(3f);
            Portrait("dead", bear.Hunter.transform, 1.7f, 1.9f, 1.6f, .1f);
            yield return Until(() => Vector3.Distance(bear.Bear.transform.position, BearAttack.Place) > 12f, 30f);
            Check(Vector3.Distance(bear.Bear.transform.position, BearAttack.Place) > 12f, "it goes away into the wood");
            Portrait("goes_away", bear.Bear.transform, 2.6f, -3f);
            Check(!bear.Hunter.CanTalk, "a dead man does not talk");
        }

        private IEnumerator Left()
        {
            Check(bear.Bear.IsDead && bear.Hunt.Kept == "SD", "the bear still lies there");
            Check(bear.Hunter.Spot.Called == "bench" && bear.Hunter.CanTalk, "the hunter sits before his hut");
            Put(BearAttack.Place - new Vector3(4f, 0f, 0f), BearAttack.Place);
            yield return Pass(1f);
            Shoot("another_day");
            Portrait("at_home", bear.Hunter.transform, 1.2f, 2.4f);
        }

        /// <summary>He stays in the saddle: they go for the horse until it falls. It gets up and bolts, does not come when he whistles, and comes once they are beaten.</summary>
        private IEnumerator Rides()
        {
            (Vector3 at, Quaternion way) = BanditCamp.OnTheRoad(CedarRoad.Wolves.Along - 62f);
            if (FindFirstObjectByType<Steed>(FindObjectsInactive.Include) == null) yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Region_Vale", UnityEngine.SceneManagement.LoadSceneMode.Additive);
            Horsemanship rider = FindFirstObjectByType<Horsemanship>();
            rider.HasHorse(at, way.eulerAngles.y);
            Steed horse = Steed.Here;
            Put(horse.transform.TransformPoint(new Vector3(-1f, 0f, 0f)), horse.transform.position);
            yield return Pass(1.2f);
            player.AskToTalk();
            yield return Until(() => rider.Riding != null && rider.Riding.InSaddle, 12f);
            if (!Check(rider.Riding != null && rider.Riding.InSaddle, "he rides")) yield break;
            int bites = 0;
            float life = Self.Fighter.Health.Current;
            for (float t = 0f; t < 45f && !horse.IsDown; t += Time.deltaTime)
            {
                Vector3 to = WolvesOfTheRoad.Den - horse.transform.position;
                float turn = Vector3.SignedAngle(horse.transform.forward, Vector3.ProjectOnPlane(to, Vector3.up), Vector3.up);
                Next = new PlayerIntent { Move = wolves.Pack.Mood == PackMood.Hunts ? new Vector2(.35f, .5f) : new Vector2(Mathf.Clamp(turn / 14f, -1f, 1f), 1f) };
                if (horse.Hurt.Bites > bites) { Say($"{t:0.0} s: bite {bites = horse.Hurt.Bites}"); Portrait("bites_the_horse_" + bites, horse.transform, 4.2f, 1.5f, 1.7f, .9f); }
                yield return null;
            }
            Next = default;
            Check(horse.IsDown, $"they bring it down: {horse.Hurt.Bites} bites");
            Check(Self.Fighter.Health.Current >= life - .1f, "not him, while he sat on it");
            for (int i = 0; i < 4; i++) { yield return Pass(.28f); Portrait("falls_" + i, horse.transform, 4.6f, 1.6f, 1.7f, .6f); }
            yield return Until(() => !player.Labours, 6f);
            Check(!player.Labours && !player.Rides, "he is on his feet again");
            Portrait("lies", horse.transform, -4.4f, 1.8f, 2.0f, .3f);
            Check(Vector3.Distance(Self.transform.position, horse.transform.position) < 5f && Mathf.Abs(Self.transform.position.y - horse.transform.position.y) < 1f, "beside it, on the ground");
            yield return Until(() => horse.Hurt.Down <= 0f, 5f);
            Check(horse.Hurt.Down <= 0f && horse.Hurt.IsAfraid, "it is up again and afraid");
            Portrait("bolts", horse.transform, 4.4f, 1.8f, 1.8f, .8f);
            float farthest = 0f;
            for (float t = 0f; t < 9f; t += Time.deltaTime) { Self.Fighter.Health.Restore(100f); farthest = Mathf.Max(farthest, Vector3.Distance(Self.transform.position, horse.transform.position)); yield return null; }
            Check(farthest > 18f, $"it runs {farthest:0} m");
            yield return Press(new PlayerIntent { Whistle = true });
            yield return Pass(.3f);
            Check(horse.Mood != HorseMood.Comes && hud.Speech == Horsemanship.TooAfraid, "he whistles, it does not come: " + hud.Speech);
            for (int i = 0; i < 3 && !wolves.Pack.IsOver; i++)
            {
                BeastFighter near = null;
                foreach (BeastFighter one in wolves.Wolves) if (!one.IsDead && (near == null || Self.DistanceTo(one.Self) < Self.DistanceTo(near.Self))) near = one;
                yield return Kills(near, 45f);
            }
            Check(wolves.Pack.IsOver, "they are beaten");
            yield return Until(() => !horse.Hurt.IsAfraid, 20f);
            yield return Pass(1f);
            yield return Press(new PlayerIntent { Whistle = true });
            yield return Until(() => horse.Mood == HorseMood.Waits && Vector3.Distance(Self.transform.position, horse.transform.position) < 6f, 30f);
            Check(Vector3.Distance(Self.transform.position, horse.transform.position) < 6f, $"now it comes: {Vector3.Distance(Self.transform.position, horse.transform.position):0.0} m");
            yield return GoesTo(horse.transform.TransformPoint(new Vector3(-1.1f, 0f, 0f)), false, () => talk.Aside.Contains("horse"), 15f, .6f);
            player.AskToTalk();
            yield return Until(() => rider.Riding != null && rider.Riding.InSaddle, 12f);
            Check(rider.Riding != null && rider.Riding.InSaddle, "and he rides on");
            Shoot("rides_on");
        }

        private IEnumerator Wolves()
        {
            Vector3 den = WolvesOfTheRoad.Den;
            (float x, float z) = CedarRoad.At(CedarRoad.Wolves.Along - 56f);
            Put(new Vector3(x, 0f, z), den);
            yield return Until(() => wolves.Pack.Mood == PackMood.Warns, 3f);
            Check(wolves.Pack.Mood == PackMood.Warns, "they have noticed him");
            yield return Pass(2.6f);
            Portrait("howls", wolves.Wolves[0].transform, 1.8f, 1.6f, 1f);
            yield return GoesTo(den, false, () => wolves.Pack.Mood == PackMood.Hunts, 25f);
            Check(wolves.Pack.Mood == PackMood.Hunts, "they come");
            for (float t = 0f; _hurt + _blocked < 2 && t < 30f; t += Time.deltaTime)
            {
                foreach (BeastFighter one in wolves.Wolves) if (one.Self.Fighter.State == CombatState.Strike && one.Self.Fighter.StateTime < .03f) Shoot("bites");
                yield return null;
            }
            Check(_hurt + _blocked >= 2, $"they bite: {_hurt} wounds, {_blocked} stopped");
            // One is wounded and he waits for what it does.
            BeastFighter hurt = wolves.Wolves[0];
            int leapt = hurt.Leaps;
            float farthest = 0f;
            hurt.Self.Pierced(Self, 4f, BodyZone.Torso, hurt.transform.position + Vector3.up * .6f, Vector3.forward);
            for (float t = 0f; hurt.Leaps == leapt && t < 12f; t += Time.deltaTime) { Self.Fighter.Health.Restore(100f); farthest = Mathf.Max(farthest, Self.DistanceTo(hurt.Self)); yield return null; }
            Check(farthest > 4.5f && hurt.Leaps > leapt, $"wounded it draws back to {farthest:0.0} m, runs and leaps");
            yield return Pass(.35f);
            Shoot("leaps_after_a_wound");
            for (int i = 0; i < 3 && !wolves.Pack.IsOver; i++)
            {
                BeastFighter near = null;
                foreach (BeastFighter one in wolves.Wolves) if (!one.IsDead && (near == null || Self.DistanceTo(one.Self) < Self.DistanceTo(near.Self))) near = one;
                yield return Kills(near, 45f);
                Check(near.IsDead, "one is dead");
            }
            Check(wolves.Pack.IsOver, "the last one runs");
            int leaps = 0;
            foreach (BeastFighter one in wolves.Wolves) leaps += one.Leaps;
            Check(leaps >= 3, $"they leap: {leaps} times");
            yield return Pass(1.2f);
            Shoot("runs");
            BeastFighter last = null;
            foreach (BeastFighter one in wolves.Wolves) if (one.IsDead && (last == null || Self.DistanceTo(one.Self) < Self.DistanceTo(last.Self))) last = one;
            yield return Shuts(last, "wolf");
            Check(_heard == HuntWords.NoKnife && talk.Aside.Length == 0, "without a knife he leaves it: " + _heard);
            player.Pack.Takes(Goods.OldKnife);
            yield return Skins(last, "wolf", false);
            yield return Until(() => Array.TrueForAll(wolves.Wolves, w => w.IsDead || !w.gameObject.activeSelf), 25f);
            Check(Array.TrueForAll(wolves.Wolves, w => w.IsDead || !w.gameObject.activeSelf), "and is gone");
        }
    }
}
