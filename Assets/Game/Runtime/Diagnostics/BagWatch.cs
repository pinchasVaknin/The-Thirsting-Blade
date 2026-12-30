using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// "-bagcheck folder" has Ren lay out his bag, look at everything in it, unroll the scroll and pack up again; with little in it, on grass, before a wall, and with somebody coming. FAILED must be 0 in bag.txt.
    /// Without a folder it begins in the Vale with everything in the bag, to be played.
    /// </summary>
    [DefaultExecutionOrder(400)] // after the bodies and the camera
    public sealed class BagWatch : Watching
    {
        [SerializeField] private BagView bag;
        [SerializeField] private ScrollView scroll;

        public static bool Runs => Asked("-bagcheck");

        protected override string Called => "-bagcheck";
        protected override string Report => "bag.txt";

        private void Fill()
        {
            foreach (Hoard one in Hoard.All) one.GoesInto(player.Pack);
        }

        protected override void Begins(bool played)
        {
            FindFirstObjectByType<Menu>().MayPause = true; // otherwise the story allows it
            if (played) Fill();
        }

        protected override IEnumerator Watch()
        {
            yield return Pass(AsPlayed ? 6f : 1.5f); // what is measured is the bag, not the loading of the game
            // Little is in it yet: only the scroll.
            yield return Opens("little", 1);
            yield return Closes();
            Fill();
            yield return Opens("much", 4);
            if (!bag.IsOpen) yield break;
            Transform hand = Bones.GetBoneTransform(HumanBodyBones.RightHand);
            for (int i = 0; i < bag.Things.Count; i++)
            {
                bag.LookAt(i);
                yield return Pass(1.1f);
                bool inside = bag.Looks.What is Belongs.Comb or Belongs.Coins or Belongs.Sandal;
                float off = Vector3.Distance(hand.position, bag.LiesAt);
                Vector3 screen = Camera.main.WorldToViewportPoint(bag.LiesAt);
                Check(bag.Looks.What == bag.Things[i].What && (inside || off < .28f), $"{bag.Looks.What}: the hand is {off * 100f:0} cm from it. {bag.Looks.Looks.Name}: {bag.Looks.Looks.Words}");
                Check(screen.x > .1f && screen.x < .9f && screen.y > .3f && screen.y < .95f && !Physics.Linecast(Camera.main.transform.position, bag.LiesAt + Vector3.up * .05f, Layers.Scenery), $"it is seen, at {screen.x:0.00} {screen.y:0.00}");
                Shoot("looks_" + bag.Looks.What);
                yield return null;
            }
            Vector3 low = bag.Middle + Self.transform.forward * 1.1f + Self.transform.right * .7f + Vector3.up * .75f;
            Snap("from_ahead", low, bag.Middle + Vector3.up * .25f, 46f);
            Next = new PlayerIntent { Look = new Vector2(3f, 0f) }; // seen from before him the arrows lie at the left
            yield return Pass(.3f);
            Next = default;
            Check(bag.Looks.What != Belongs.Arrows, "the mouse leads him away from the arrows, to " + bag.Looks.What);
            Check(!player.Pack.HasEmptied("nothing"), "nothing is lost");
            // The scroll.
            bag.LookAt(0);
            yield return Pass(.3f);
            Check(scroll.Open(), "the scroll is unrolled where it lies");
            for (int i = 0; i < 12; i++) yield return null;
            Shoot("scroll_unrolls");
            for (float t = 0f; t < 1.6f; t += Time.unscaledDeltaTime) yield return null;
            foreach (int i in new[] { 0, 1, 2, 3, 4, 7, 10 })
            {
                scroll.LookAt(i);
                for (float t = 0f; t < .9f; t += Time.unscaledDeltaTime) yield return null;
                string name = scroll.Looks.Picture ?? "blot";
                Shoot("scroll_" + name);
                yield return null;
                scroll.Wake();
                float next = .35f;
                int began = Time.frameCount;
                float since = Time.realtimeSinceStartup;
                for (float t = 0f; t < (i < 4 ? 2.4f : 1f); t += Time.unscaledDeltaTime)
                {
                    if (t >= next) { next += i < 4 ? .33f : .4f; Shoot($"burns_{name}"); }
                    yield return null;
                }
                float each = (Time.realtimeSinceStartup - since) * 1000f / (Time.frameCount - began);
                if (AsPlayed) Check(each < 17.5f, $"{each:0.0} ms for each frame of the fire");
                Check(scroll.ShowsHim == (scroll.Looks.State == Skilled.Has), $"{name}: he {(scroll.ShowsHim ? "is seen behind it" : "is not seen")}");
            }
            Check(GameTime.Paused && bag.IsOpen, "the world waits meanwhile");
            scroll.Close();
            for (int i = 0; i < 5; i++) yield return null;
            Check(!GameTime.Paused && bag.IsOpen, "and the bag is still open");
            yield return Closes();
            Check(cameraRig.Director == null && !hud.Quiet, "camera and interface are as before");
            yield return Press(new PlayerIntent { Move = Vector2.up });
            // Before a wall he turns to where there is room.
            if (Physics.Raycast(Self.transform.position + Vector3.up, Self.transform.forward, out RaycastHit wall, 80f, Layers.Scenery))
            {
                Vector3 at = wall.point + wall.normal * .6f;
                Put(new Vector3(at.x, Self.transform.position.y, at.z), wall.point);
                yield return Pass(.6f);
                yield return Opens("before_a_wall", 4);
                yield return Closes();
            }
            // Broken off in the middle.
            yield return Press(new PlayerIntent { Bag = true });
            yield return Pass(2.4f);
            yield return Press(new PlayerIntent { Dodge = true });
            for (float t = 0f; bag.Going && t < 6f; t += Step) yield return null;
            Check(!bag.Going && !player.Works, "left in the middle he packs up");
            Vector3 stood = Self.transform.position;
            Next = new PlayerIntent { Move = Vector2.down }; // away from the wall
            yield return Pass(.8f);
            Next = default;
            Check(Vector3.Distance(stood, Self.transform.position) > .4f, "and walks on");
        }

        private IEnumerator Opens(string name, int things)
        {
            Vector3 stood = Self.transform.position;
            yield return Press(new PlayerIntent { Bag = true });
            Check(bag.Going, name + ": he begins");
            float t = 0f, shot = 0f, seen = .2f, longest = 0f, at = 0f;
            int late = 0;
            for (; bag.Going && !bag.IsOpen && t < 11f; t += Step)
            {
                float took = Time.unscaledDeltaTime * 1000f;
                if (took > 25f) late++;
                if (took > longest) (longest, at) = (took, t);
                if (t >= shot) { shot += .4f; Snap(name + "_opens", bag.Middle + Self.transform.forward * 1.5f + Self.transform.right * 1.2f + Vector3.up * .9f, bag.Middle - Self.transform.forward * .25f + Vector3.up * .35f, 44f); }
                else if (t >= seen) { seen += t > 4.6f && t < 6.6f ? .15f : .4f; Shoot(name + "_seen"); } // and as the player sees it, the corners falling apart closely
                yield return null;
            }
            Check(bag.IsOpen, $"{name}: open after {t:0.0} s");
            if (AsPlayed) Check(late < 4, $"{late} late frames meanwhile, the longest {longest:0} ms after {at:0.0} s");
            Check(bag.Things.Count == things, $"{bag.Things.Count} things lie there");
            Check(Vector3.Distance(stood, Self.transform.position) < .25f, "he stays where he was");
            yield return Pass(.8f);
            Shoot(name + "_open");
        }

        private IEnumerator Closes()
        {
            yield return Press(new PlayerIntent { Bag = true });
            Check(!bag.IsOpen, "he packs up");
            for (float t = 0f; bag.Going && t < 8f; t += Step) yield return null;
            yield return Pass(1f);
            Check(!bag.Going && !player.Works, "all is packed and he stands");
        }
    }
}
