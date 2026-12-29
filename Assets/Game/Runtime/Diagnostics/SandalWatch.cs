using System;
using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// "-sandalcheck folder": meets the man with the sandal, puts the sword away and goes on. FAILED must be 0 in sandal.txt.
    /// With "-waits" he tries to spoil it: draws too early, stands there with the sword in his hand, walks round him, walks off, and strikes him in the end; "-fights" he beats him, cuts at him in vain, puts the sword away and helps him up;
    /// "-kills" he kills him and takes the sandal; "-late" he kills him later, where he sits wounded; "-rides" he comes on horseback; "-beaten" he loses; "-parted", "-hurt", "-dead" he comes back on another day and sends him home, or finds the sandal;
    /// "-home", "-gohei", "-told" are the village afterwards. They can all run at the same time. "-asplayed" measures the frames. Without a folder it begins on the road before him, to be played.
    /// </summary>
    [DefaultExecutionOrder(400)] // after the bodies and the camera
    public sealed class SandalWatch : Watching
    {
        [SerializeField] private SandalMeeting meeting;
        [SerializeField] private Homecoming homecoming;

        protected override string Called => "-sandalcheck";
        protected override string Report => "sandal.txt";

        private static bool InTheVale => Asked("-home") || Asked("-gohei") || Asked("-told");
        private Mender Mender => meeting.Mender;
        private Bandit Man => meeting.Man;
        private static Vector3 At(float right, float ahead) => SandalMeeting.At(right, ahead);
        private Vector3 Him => Man.transform.position;
        private float Away => Self.DistanceTo(Man.Self);
        private string _heard = "";
        private bool _helped;

        protected override void Begins(bool played)
        {
            if (InTheVale) { StartCoroutine(OpensTheVale()); return; }
            (Vector3 at, Quaternion way) = BanditCamp.OnTheRoad(CedarRoad.Mender.Along - (Asked("-asplayed") ? 130f : played ? 50f : 30f));
            at.y = 60f;
            player.transform.SetPositionAndRotation(at, way);
            FindFirstObjectByType<GameSession>().WakeAt(at, way);
        }

        private IEnumerator OpensTheVale()
        {
            while (!streamer.Ready || meeting.Mender == null) yield return null;
            homecoming.Open(who => false, null);
        }

        protected override void Update()
        {
            base.Update();
            if (Self == null) return;
            float took = Time.unscaledDeltaTime * 1000f;
            if (AsPlayed && took > 25f) Say($"{Time.unscaledTime:0.0} s: {took:0} ms, {Mender?.Stage}");
            if (hud.Speech.Length > 0 && hud.Speech != _heard) Say($"[{_heard = hud.Speech}]");
        }

        private IEnumerator Until(Func<bool> there, float most) { for (float t = 0f; !there() && t < most; t += AsPlayed ? Time.deltaTime : Step) yield return null; }
        private void Look(string name, float right, float ahead, float high, float toRight, float toAhead, float looks, float angle) => Snap(name, At(right, ahead) + Vector3.up * high, At(toRight, toAhead) + Vector3.up * looks, angle);
        private void Portrait(string name, Transform one, float side, float far, float high, float looks, float angle = 42f) => Snap(name, one.position + one.rotation * new Vector3(side, high, far), one.position + Vector3.up * looks, angle);

        protected override IEnumerator Watch()
        {
            if (InTheVale) { yield return Vale(); yield break; }
            if (AsPlayed) yield return GoesTo(BanditCamp.OnTheRoad(CedarRoad.Mender.Along - 80f).At, true, null, 40f, 1.5f); // from where he is not there yet
            yield return Until(() => meeting.Ready, 30f);
            if (!Check(meeting.Ready, "he is there")) yield break;
            yield return Pass(1f);
            if (Asked("-waits")) yield return Waits();
            else if (Asked("-fights")) yield return Fights();
            else if (Asked("-kills")) yield return Kills();
            else if (Asked("-late")) yield return KillsLater();
            else if (Asked("-rides")) yield return Rides();
            else if (Asked("-beaten")) yield return Beaten();
            else if (Asked("-parted") || Asked("-hurt") || Asked("-dead")) yield return AnotherDay();
            else yield return SendsHome();
        }

        // ------------------------------------------------ parts of it
        /// <summary>Goes to him and hears him out.</summary>
        private IEnumerator Talks(bool skips)
        {
            Check(meeting.Seated >= 1f && Mender.Stage == MenderStage.Mends && Self.Target == null, "he sits on the trunk and mends");
            if (!skips)
            {
                Look("the_place", 4.5f, 6.5f, 2.4f, 0f, 0f, .7f, 50f);
                for (int i = 0; i < 3; i++) { Portrait("mends_" + i, Man.transform, .7f, 1.0f, 1.1f, .72f, 48f); yield return Pass(.8f); }
                Snap("the_sandal", Him + Man.transform.rotation * new Vector3(.30f, 1.05f, .45f), meeting.Sandal.position, 34f);
                Snap("mends_side", Him + Man.transform.rotation * new Vector3(2.1f, 1.0f, -.2f), Him + Vector3.up * .6f - Man.transform.forward * .4f, 42f);
            }
            (Vector3 on, _) = BanditCamp.OnTheRoad(CedarRoad.Mender.Along);
            yield return GoesTo(on, false, () => talk.Busy, 40f, .6f);
            Check(talk.Busy, $"he speaks first, {Away:0.0} m away: {hud.Speech}");
            Shoot("speaks");
            bool looked = false;
            for (float t = 0f; t < 90f && Mender.Stage == MenderStage.Mends; t += Step)
            {
                if (hud.Speech == MenderWords.SeesTheSword && !looked) { looked = true; yield return Pass(.7f); Shoot("sees_the_sword"); Portrait("looks_up", Man.transform, .35f, 1.5f, 1.1f, .95f, 36f); }
                if (skips) Next = new PlayerIntent { HoldsTalk = t > .3f };
                else if (t % 1.1f < Step) Next = new PlayerIntent { Talk = true };
                else Next = default;
                yield return null;
            }
            Next = default;
            Check(Mender.Stage == MenderStage.Armed && Mender.Met, "he has seen the sword");
            for (int i = 0; i < 5; i++) { yield return Pass(.35f); if (!skips) Portrait("draws_" + i, Man.transform, 1.5f, 2.2f, 1.4f, .9f, 48f); }
            yield return Pass(1f);
            Check(Man.Self.SwordDrawn && Man.Self.BladeReady && Self.SwordDrawn, "both swords are drawn");
            Check(Self.Target == null && Man.Self.Target == null, "and nobody fights yet");
            Check(meeting.Seated <= 0f && Man.Body.OnTheGround == false, "he stands");
            Shoot("armed");
            Portrait("trembles", Man.transform, .5f, 1.7f, 1.4f, 1.15f, 40f);
            float least = 9f, most = -9f;
            for (float t = 0f; t < 1f; t += Step) { float y = Man.Body.Sword.forward.y; (least, most) = (Mathf.Min(least, y), Mathf.Max(most, y)); yield return null; }
            Check(most - least > .015f && most - least < .16f, $"the point trembles, {most - least:0.000}");
            Check(talk.Aside.Contains("Put the sword away"), "offered: " + talk.Aside);
        }

        private IEnumerator Sheathes()
        {
            yield return Press(new PlayerIntent { ToggleSword = true });
            yield return Until(() => Mender.Stage != MenderStage.Armed && Mender.Stage != MenderStage.Kneels, 4f);
        }

        private IEnumerator Listens(float most)
        {
            yield return Until(() => talk.Busy, 3f);
            for (float t = 0f; t < most && talk.Busy; t += Step) { Next = t % 1.3f < Step && t > .6f ? new PlayerIntent { Talk = true } : default; yield return null; }
            Next = default;
            yield return Pass(.2f);
        }

        private IEnumerator Strikes(float most)
        {
            for (float t = 0f; t < most && Mender.Stage != MenderStage.Fights; t += Step)
            {
                Vector3 to = Him - Self.transform.position;
                bool ready = Self.BladeReady && Self.Fighter.CanAct && to.magnitude < 1.7f && Vector3.Angle(Self.transform.forward, to) < 25f;
                Next = new PlayerIntent { Move = to.magnitude > 1.45f || Vector3.Angle(Self.transform.forward, to) > 20f ? Toward(to) : Vector2.zero, Thrust = ready, ToggleSword = !Self.SwordDrawn && t % 1.5f < Step };
                yield return null;
            }
            Next = default;
        }

        private IEnumerator Beats()
        {
            var bot = new DuelBot(player, 5);
            yield return Pass(.5f);
            Check(Self.Target == Man.Self && Man.Self.Target == Self, "now they fight");
            for (float t = 0f; t < 6f && !Man.Self.Fighter.IsOut; t += Step)
            {
                Self.Fighter.Health.Restore(200f);
                Next = Self.Target != null ? bot.Fight() : default;
                if (t % 1.7f < Step) Shoot("fight");
                yield return null;
            }
            Next = default;
            for (int k = 0; k < 60 && !Man.Self.Fighter.IsOut; k++) Man.Self.Fighter.Pierce(8f, BodyZone.Torso);
            for (int i = 0; i < 6; i++) { yield return Pass(.35f); Portrait("kneels_" + i, Man.transform, 1.6f, 1.9f, 1.3f, .7f, 48f); }
            yield return Pass(2f);
            Check(Mender.Stage == MenderStage.Kneels && Man.Self.Fighter.IsBeaten && meeting.Seated >= 1f, $"he is on his knees ({Mender.Stage}, {meeting.Seated:0.0})");
            Check(_heard.Contains("There is nobody to tell"), "he says: " + _heard);
            Check(Self.SwordDrawn && Self.Target == null, "Ren still has the sword in his hand");
            Shoot("on_his_knees");
            Portrait("on_his_knees_near", Man.transform, .5f, 1.6f, .9f, .6f, 40f);
            Snap("on_his_knees_side", Him + Man.transform.right * 2f + Vector3.up * .9f, Him + Vector3.up * .55f, 40f);
        }

        /// <summary>To where he can be spoken to, whatever he does.</summary>
        private IEnumerator Beside()
        {
            Vector3 goal = Him + Man.transform.forward * 1.5f + Man.transform.right * .3f;
            yield return GoesTo(goal, false, null, 25f, .35f);
            yield return GoesTo(Him, false, () => Vector3.Angle(Self.transform.forward, Vector3.ProjectOnPlane(Him - Self.transform.position, Vector3.up)) < 30f, 2f);
            yield return Until(() => talk.Aside.Length > 0, 4f);
        }

        private IEnumerator GoesHome(bool hurt)
        {
            yield return Beside();
            Check(talk.Aside.Contains("Talk to Daikichi"), "offered: " + talk.Aside);
            yield return Press(new PlayerIntent { Talk = true });
            yield return Pass(1.2f);
            Shoot("the_vale_is_near");
            yield return Listens(60f);
            Check(meeting.Leaves, "he gets up");
            for (int i = 0; i < 12 && !talk.Busy; i++) { Portrait("gets_up_" + i.ToString("00"), Man.transform, 1.5f, 2.1f, 1.3f, .75f, 50f); yield return Pass(.42f); }
            yield return Until(() => talk.Busy, 6f);
            Check(hud.Speech.Contains("If he shuts the door"), "at last: " + hud.Speech);
            Shoot("if_he_shuts_the_door");
            Portrait("empty_hands", Man.transform, .9f, 2.4f, 1.3f, .85f, 48f);
            yield return Listens(20f);
            Check(Mender.Stage == MenderStage.Home, "he goes home");
            Vector3 from = Him;
            yield return Pass(3f);
            Portrait("walks", Man.transform, 1.8f, 1.9f, 1.4f, .85f, 50f);
            Shoot("he_goes");
            yield return Pass(4f);
            CedarRoad.Distance(from.x, from.z, out float was);
            CedarRoad.Distance(Him.x, Him.z, out float now);
            Check(now < was - (hurt ? 2.5f : 3.5f) && !meeting.IsGone, $"south along the road, {was - now:0.0} m, and he does not vanish while he is seen");
            // Turned away from him he may be gone.
            yield return GoesTo(BanditCamp.OnTheRoad(CedarRoad.Mender.Along + 26f).At, true, null, 25f, 1f);
            yield return Until(() => meeting.IsGone, 12f);
            Check(meeting.IsGone && !Man.gameObject.activeInHierarchy, "nobody has seen where to");
            Check(Mender.From(Mender.Kept).Stage == MenderStage.Home, "it is kept: " + Mender.Kept);
        }

        // ------------------------------------------------ the courses
        private IEnumerator SendsHome()
        {
            if (AsPlayed) yield return GoesTo(BanditCamp.OnTheRoad(CedarRoad.Mender.Along - 14f).At, true, () => false, 40f, 1.5f);
            yield return Talks(AsPlayed);
            yield return Sheathes();
            Check(Mender.Stage == MenderStage.Parted, "the sword away, and it is over");
            yield return Pass(1f);
            Shoot("what_are_you_doing");
            yield return Listens(30f);
            Check(_heard.Contains("I saw nobody") && !Man.Self.SwordDrawn, "he lets him go: " + _heard);
            if (AsPlayed) { yield return Pass(5f); yield break; }
            yield return GoesTo(BanditCamp.OnTheRoad(CedarRoad.Mender.Along + 13f).At, false, null, 25f, 1f);
            yield return Until(() => meeting.Seated >= 1f, 12f);
            yield return Pass(1f);
            Check(meeting.Seated >= 1f && Self.Target == null, "he sits down again and mends");
            Portrait("mends_again", Man.transform, .7f, 1.2f, 1.1f, .72f, 48f);
            Snap("the_sandal_again", Him + Man.transform.rotation * new Vector3(.30f, 1.05f, .45f), meeting.Sandal.position, 34f);
        }

        private IEnumerator Waits()
        {
            // Before the talk no sword comes out, and nobody is struck.
            Put(At(1f, 12f), Him);
            yield return Pass(.5f);
            yield return Press(new PlayerIntent { ToggleSword = true });
            for (int i = 0; i < 4; i++) { yield return Press(new PlayerIntent { Thrust = true }); yield return Pass(.4f); }
            Check(!Self.SwordDrawn && Mender.Stage == MenderStage.Mends && meeting.Seated >= 1f, "before the talk the sword stays in its scabbard");
            // Round behind him.
            foreach (Vector3 to in new[] { At(8f, 8f), At(8f, -4f), At(2f, -5.2f) }) yield return GoesTo(to, true, () => talk.Busy, 8f, .8f);
            yield return Until(() => talk.Busy, 4f);
            Check(talk.Busy, "from behind too he speaks first");
            yield return Pass(1f);
            Shoot("from_behind");
            for (float t = 0f; t < 30f && Mender.Stage == MenderStage.Mends; t += Step) { Next = new PlayerIntent { HoldsTalk = t > .3f }; yield return null; }
            Next = default;
            yield return Pass(2.5f);
            Check(Mender.Stage == MenderStage.Armed && Man.Self.BladeReady, "he has drawn");
            Vector3 stood = Him;
            yield return Pass(15f);
            foreach (Vector3 to in new[] { At(3f, 1f), At(2.6f, 3.6f), At(-2.6f, 3.6f), At(-3f, 1f), At(0f, 3.4f) }) yield return GoesTo(to, false, null, 7f, .5f);
            yield return Pass(1f);
            Check(Mender.Stage == MenderStage.Armed && Self.Target == null && Man.Self.Target == null && Self.SwordDrawn, "half a minute with the sword in his hand, and round him: he waits");
            Check(Vector3.Distance(stood, Him) < .3f && Vector3.Angle(Man.transform.forward, Vector3.ProjectOnPlane(Self.transform.position - Him, Vector3.up)) < 15f, "he stays where he is and does not take his eyes off him");
            Shoot("he_waits");
            yield return GoesTo(BanditCamp.OnTheRoad(CedarRoad.Mender.Along + 22f).At, true, null, 15f, 1f);
            Check(Mender.Stage == MenderStage.Parted, "who walks off with the sword in his hand has left him");
            yield return Until(() => meeting.Seated >= 1f, 12f);
            yield return Pass(6f);
            Check(!Self.SwordDrawn && meeting.Seated >= 1f, "both swords are away");
            // Struck in the end, where he sits.
            yield return GoesTo(At(.3f, 2.6f), true, null, 15f, .4f);
            yield return Strikes(12f);
            Check(Mender.Stage == MenderStage.Fights, "a blow, and he fights: " + Mender.Stage);
            for (int i = 0; i < 4; i++) { yield return Pass(.4f); Portrait("jumps_up_" + i, Man.transform, 1.8f, 2.2f, 1.4f, .8f, 50f); }
            yield return Pass(1f);
            Check(meeting.Seated <= 0f && Man.Self.SwordDrawn && Man.Self.Target == Self || Man.Self.Fighter.IsOut, "he is on his feet");
            // Ren runs away from it.
            Put(BanditCamp.OnTheRoad(CedarRoad.Mender.Along - 62f).At, Him);
            yield return Pass(1f);
            Check(Mender.Stage == MenderStage.Parted && Self.Target == null, "Ren is gone, and he does not follow: " + Mender.Stage);
        }

        private IEnumerator Fights()
        {
            yield return Talks(true);
            yield return Strikes(8f);
            Check(Mender.Stage == MenderStage.Fights, "Ren strikes, and only then he fights");
            yield return Beats();
            Shoot("cuts_in_vain");
            for (int i = 0; i < 4; i++) { yield return Press(new PlayerIntent { Thrust = true }); yield return Pass(.4f); }
            for (float t = 0f; t < .4f; t += Step) { Next = new PlayerIntent { Grip = true }; yield return null; }
            Next = default;
            yield return Pass(8f);
            Check(Man.Self.Fighter.IsBeaten && Mender.Stage == MenderStage.Kneels && Self.SwordDrawn, "cuts and a short press do nothing to him, and nothing is decided by waiting");
            yield return Sheathes();
            Check(Mender.Stage == MenderStage.Hurt, "the sword away: he lives");
            yield return Pass(1f);
            Shoot("a_boy_to_tell");
            for (int i = 0; i < 9; i++) { Portrait("takes_it_up_" + i, Man.transform, 1.0f, 1.5f, 1.0f, .5f, 46f); yield return Pass(.3f); }
            yield return Listens(20f);
            Check(_heard.Contains("Give me your arm"), "he says: " + _heard);
            yield return Until(() => player.Works, 4f);
            Check(player.Works, "Ren goes to him");
            for (int i = 0; i < 14 && player.Works; i++) { Vector3 middle = (Him + Self.transform.position) * .5f, side = Vector3.Cross(Vector3.up, Him - Self.transform.position).normalized; Snap("helps_" + i.ToString("00"), middle + side * 2.4f + Vector3.up * 1.1f, middle + Vector3.up * .85f, 46f); _helped |= Body.Seated > .9f; yield return Pass(.3f); }
            yield return Until(() => !player.Works, 5f);
            Check(_helped, "Ren has given him his hand");
            Check(meeting.Seated <= .02f || Man.Body.Seat == SeatKind.Bench, "he stands");
            Portrait("limps", Man.transform, 1.5f, 1.9f, 1.4f, .85f, 48f);
            yield return Until(() => meeting.Seated >= 1f && Man.Body.Seat == SeatKind.Bench, 40f);
            Check(meeting.Seated >= 1f && Vector3.Distance(Him, At(0f, .58f)) < .15f, "he sits on the trunk and holds the wound");
            Portrait("sits_wounded", Man.transform, .7f, 1.6f, 1.2f, .75f, 48f);
            yield return Beside();
            Check(talk.Aside.Contains("Talk to Daikichi"), "and can be spoken to: " + talk.Aside);
        }

        private IEnumerator Holds()
        {
            yield return GoesTo(Him + Vector3.ProjectOnPlane(Self.transform.position - Him, Vector3.up).normalized * 1.4f, false, null, 6f, .3f);
            yield return Pass(.4f);
            for (float t = 0f; t < 3f && !player.Labours; t += Step) { Next = new PlayerIntent { Grip = true }; yield return null; }
            Next = default;
            Check(player.Labours, "the button kept down: he does it");
            Transform eye = Camera.main.transform;
            for (int i = 0; i < 34 && player.Labours; i++) { if (i % 2 == 0) Shoot("finishes"); yield return Pass(.25f); }
            Check(Man.Self.Fighter.IsDead && Mender.Stage == MenderStage.Dead, "he is dead");
            Check(_heard == MenderWords.LastWords, "the last he says: " + _heard);
            yield return Until(() => !player.Labours && !meeting.Thirst.Drinks, 12f);
            yield return Pass(2.5f);
            Check(meeting.Thirst.Drunk == 1, "the sword has drunk him");
            Portrait("dead", Man.transform, 1.9f, .6f, 1.9f, .1f, 52f);
            Check(meeting.Sandal.gameObject.activeSelf && meeting.Sandal.position.y < Him.y + .2f, "the sandal lies beside him");
            Snap("the_sandal_lies", meeting.Sandal.position + new Vector3(.5f, .8f, .5f), meeting.Sandal.position, 34f);
            yield return Until(() => !Self.SwordDrawn, 9f);
            Vector3 there = meeting.Sandal.position;
            yield return GoesTo(there + Vector3.ProjectOnPlane(Self.transform.position - there, Vector3.up).normalized * .7f, false, null, 8f, .25f);
            yield return Until(() => talk.Aside.Length > 0, 3f);
            Check(talk.Aside == "E  Take the sandal", "offered: " + talk.Aside);
            yield return Press(new PlayerIntent { Talk = true });
            for (int i = 0; i < 4; i++) { yield return Pass(.6f); Shoot("takes_it"); }
            yield return Pass(1.6f);
            Shoot("found");
            Check(Mender.SandalTaken && !meeting.Sandal.gameObject.activeSelf && Mender.Kept == "d10", "he has the sandal: " + Mender.Kept);
            Check(!talk.Aside.Contains("sandal") && !player.KeepsSword, "and nothing more is offered");
        }

        private IEnumerator Kills()
        {
            yield return Talks(true);
            yield return Strikes(8f);
            yield return Beats();
            yield return Holds();
        }

        private IEnumerator KillsLater()
        {
            yield return Beside();
            Check(meeting.Seated >= 1f && Mender.Stage == MenderStage.Hurt, "he sits there wounded");
            yield return Press(new PlayerIntent { ToggleSword = true });
            yield return Pass(1.6f);
            Check(talk.Aside.Contains("Finish him"), "offered: " + talk.Aside);
            yield return Holds();
        }

        private IEnumerator Rides()
        {
            (Vector3 at, Quaternion way) = BanditCamp.OnTheRoad(CedarRoad.Mender.Along - 45f);
            Put(at, at + way * Vector3.forward);
            if (FindFirstObjectByType<Steed>(FindObjectsInactive.Include) == null) yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Region_Vale", UnityEngine.SceneManagement.LoadSceneMode.Additive); // it is still at the camp
            FindFirstObjectByType<Horsemanship>().HasHorse(at + way * new Vector3(1.6f, 0f, .4f), way.eulerAngles.y);
            yield return Pass(1f);
            yield return Press(new PlayerIntent { Talk = true });
            yield return Until(() => player.Rides, 12f);
            yield return Pass(1f);
            Check(player.Rides, "he is in the saddle");
            for (float t = 0f; t < 30f && player.Rides && Away > 8f; t += Step)
            {
                CedarRoad.Distance(Self.transform.position.x, Self.transform.position.z, out float along);
                Next = new PlayerIntent { Move = Toward(BanditCamp.OnTheRoad(along + 9f).At - Self.transform.position), Run = true };
                yield return null;
            }
            Next = default;
            yield return Until(() => !player.Rides && !player.Labours, 12f);
            Check(!player.Rides, $"the horse stops before him, {Away:0.0} m");
            yield return GoesTo(Him + Man.transform.forward * 3f, false, () => talk.Busy, 15f, .8f);
            Check(talk.Busy && hud.Speech.Length > 0, "he speaks: " + hud.Speech);
            yield return Pass(1f);
            Shoot("the_horse_waits");
            for (float t = 0f; t < 30f && Mender.Stage == MenderStage.Mends; t += Step) { Next = new PlayerIntent { HoldsTalk = t > .3f }; yield return null; }
            Next = default;
            yield return Pass(2f);
            Check(Mender.Stage == MenderStage.Armed && Self.SwordDrawn, "and draws");
        }

        private IEnumerator Beaten()
        {
            yield return Talks(true);
            yield return Strikes(8f);
            yield return Pass(1f);
            for (int i = 0; i < 60 && !Self.Fighter.IsDead; i++) Self.Fighter.Pierce(30f, BodyZone.Torso);
            Check(Self.Fighter.IsDead, "Ren is beaten");
            yield return Until(() => !Self.Fighter.IsDead, 25f);
            yield return Pass(2f);
            Check(Away > 14f && Away < 34f && Self.Target == null, $"he wakes up on the road, {Away:0} m before him");
            Check(Mender.Stage == MenderStage.Mends && meeting.Seated >= 1f && !Man.Self.SwordDrawn, "he sits there and mends");
            Portrait("mends_after", Man.transform, .7f, 1.3f, 1.1f, .72f, 48f);
            yield return GoesTo(BanditCamp.OnTheRoad(CedarRoad.Mender.Along).At, false, () => Mender.Stage == MenderStage.Armed, 30f, .5f);
            yield return Pass(2.5f);
            Check(Mender.Stage == MenderStage.Armed && Man.Self.BladeReady && Self.SwordDrawn, "they have spoken already: he gets up and draws");
            yield return Sheathes();
            Check(Mender.Stage == MenderStage.Parted, "and it can still end well");
        }

        private IEnumerator AnotherDay()
        {
            Put(At(1.2f, 5f), Him);
            yield return Pass(1.5f);
            Shoot("another_day");
            Look("as_he_was_left", 2.6f, 3.6f, 1.6f, .3f, .9f, .4f, 55f);
            Check(Self.Target == null, "nobody fights");
            if (Mender.Stage == MenderStage.Dead)
            {
                Check(Man.Lies && Man.Self.Fighter.IsDead && meeting.Sandal.gameObject.activeSelf, "he lies there with the sandal");
                yield return GoesTo(meeting.Sandal.position, false, () => talk.Aside.Length > 0, 8f, .5f);
                Check(talk.Aside == "E  Take the sandal", "offered: " + talk.Aside);
                yield break;
            }
            Check(meeting.Seated >= 1f, "he sits on the trunk");
            yield return GoesHome(Mender.Stage == MenderStage.Hurt);
        }

        // ------------------------------------------------ in the Vale
        private IEnumerator Vale()
        {
            yield return Until(() => homecoming.Gohei != null, 10f);
            VillagerMind gohei = homecoming.Gohei, he = homecoming.Daikichi, sota = null;
            foreach (VillagerMind who in VillagerMind.All) if (who.Name == MenderWords.Sota) sota = who;
            if (!Check(gohei != null && he != null && sota != null, "Gohei, his son and Sota")) yield break;
            Self.Motor.Teleport(gohei.transform.position + new Vector3(-24f, 1f, 9f), Quaternion.identity);
            yield return Pass(2f);
            if (Asked("-home"))
            {
                Check(homecoming.IsHome && he.gameObject.activeInHierarchy, "he is home");
                yield return Pass(2f);
                Portrait("at_the_table", he.transform, .8f, 1.5f, 1.2f, .6f, 55f);
                Portrait("at_the_table_side", he.transform, -1.5f, .5f, 1.2f, .5f, 60f);
                foreach (VillagerMind who in VillagerMind.All) if (who.Name == "Ume") who.Talk = null; // with much to say she comes first, and may
                yield return Hear(he, MenderWords.AtHome(MenderWords.Daikichi));
                yield return Hear(sota, MenderWords.AtHome(MenderWords.Sota));
                Beside(gohei, 1.7f);
                yield return Until(() => hud.Offered.Contains("Gohei"), 4f);
                Check(hud.Offered.Contains("Gohei"), "offered: " + hud.Offered);
                yield return Press(new PlayerIntent { Talk = true });
                yield return Pass(1.5f);
                Shoot("gohei_tells");
                yield return Listens(30f);
                Check(_heard.Contains("soup"), "he says: " + _heard);
                yield break;
            }
            bool told = Asked("-told");
            Self.Motor.Teleport(gohei.transform.position + gohei.transform.rotation * new Vector3(3f, .3f, 11f), Quaternion.identity);
            cameraRig.LookAlong(Quaternion.LookRotation(Vector3.ProjectOnPlane(Self.transform.position - gohei.transform.position, Vector3.up)).eulerAngles.y); // away from him
            yield return Until(() => homecoming.Hoe != null, 6f);
            Check(homecoming.Hoe != null, "Gohei has his hoe in the field");
            for (int i = 0; i < 8; i++) { Portrait("hoes_" + i, gohei.transform, 1.9f, 1.3f, 1.4f, .7f, 52f); yield return Pass(.4f); }
            if (told) { yield return Silent(gohei, sota, false); yield break; }
            Vector3 before = gohei.transform.position + gohei.transform.forward * 7f;
            Put(before, gohei.transform.position);
            yield return Pass(.4f);
            yield return GoesTo(gohei.transform.position, false, () => homecoming.Tells, 12f, 1.6f);
            Check(homecoming.Tells, "he sees what Ren carries");
            for (int i = 0; i < 14 && !talk.Busy; i++) { Portrait("lays_it_down_" + i.ToString("00"), gohei.transform, 1.9f, 1.5f, 1.4f, .7f, 52f); yield return Pass(.4f); }
            yield return Until(() => talk.Busy && hud.Speech.Length > 0, 8f);
            Check(hud.Speech.StartsWith("I made that one"), "he says: " + hud.Speech);
            for (float t = 0f; t < 60f && talk.Busy; t += Step) { if (t % 2.2f < Step && t > .5f) Shoot("gohei"); Next = t % 2.2f > 2.2f - Step * 1.5f ? new PlayerIntent { Talk = true } : default; yield return null; }
            Next = default;
            Check(_heard.Contains("lie any more"), "at last: " + _heard);
            for (int i = 0; i < 14 && homecoming.Tells; i++) { Portrait("takes_it_up_" + i.ToString("00"), gohei.transform, 1.9f, 1.5f, 1.4f, .7f, 52f); if (i % 3 == 0) Shoot("turns"); yield return Pass(.42f); }
            yield return Until(() => !homecoming.Tells, 8f);
            yield return Pass(1.5f);
            Check(Mender.Told && Mender.Kept == "d11", "it is kept: " + Mender.Kept);
            Shoot("his_back");
            yield return Silent(gohei, sota, true);
        }

        private void Beside(VillagerMind who, float far) => Put(who.transform.position + who.transform.forward * far, who.transform.position);

        private IEnumerator Hear(VillagerMind who, string words)
        {
            Vector3 at = who.transform.position + who.transform.forward * 1.6f;
            if (who.Name == MenderWords.Daikichi) at = who.transform.position + who.transform.rotation * new Vector3(1.05f, 0f, .1f); // before him is the fire
            Self.Motor.Teleport(at + Vector3.up * .1f, Quaternion.LookRotation(Vector3.ProjectOnPlane(who.transform.position - at, Vector3.up)));
            yield return Pass(1f);
            Say($"{who.Name} at {who.transform.position}, Ren {Self.transform.position}, {who.CanTalk}, offered {hud.Offered}");
            if (_heard != words) yield return Press(new PlayerIntent { Talk = true });
            yield return Until(() => _heard == words, 12f);
            Shoot("hears_" + who.Name);
            Check(_heard == words, $"{who.Name}: {_heard}");
        }

        private IEnumerator Silent(VillagerMind gohei, VillagerMind sota, bool saw)
        {
            string last = _heard;
            foreach (VillagerMind who in new[] { gohei, sota })
            {
                Put(who.transform.position - who.transform.forward * 1.5f, who.transform.position);
                yield return Pass(1f);
                bool alone = who == gohei; // near the boy others stand who do answer
                for (int i = 0; i < 3 && alone; i++) { yield return Press(new PlayerIntent { Talk = true }); yield return Pass(.8f); }
                yield return Pass(1.5f);
                Shoot("silent_" + who.Name);
                Check((_heard == last || !alone) && !hud.Offered.Contains(who.Name) && who.Shuns, $"{who.Name} has no word for him");
            }
            if (!saw) yield break;
            Vector3 back = gohei.transform.forward;
            Put(gohei.transform.position + back * 2f, gohei.transform.position);
            yield return Pass(3f);
            Check(Vector3.Angle(back, gohei.transform.forward) < 5f, "he does not turn after him");
        }
    }
}
