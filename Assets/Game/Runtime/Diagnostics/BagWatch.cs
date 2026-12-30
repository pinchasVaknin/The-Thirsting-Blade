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
            player.Pack.TakesForestMap();
            player.Pack.TakeBow(30);
            foreach (var (what, count) in new[] { (Goods.WolfPelt, 12), (Goods.BearPelt, 5), (Goods.Fang, 14), (Goods.Meat, 3), (Goods.OldKnife, 1), (Goods.HunterKnife, 1) }) player.Pack.Takes(what, count);
            bag.WithSandal = true;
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
            yield return Opens("much", System.Enum.GetValues(typeof(Belongs)).Length);
            if (!bag.IsOpen) yield break;
            Transform view = Camera.main.transform, head = Bones.GetBoneTransform(HumanBodyBones.Head);
            Check(Vector3.Distance(view.position, head.position) < .30f && view.forward.y < -.6f && view.forward.y > -.94f, $"seen with his own eyes: {Vector3.Distance(view.position, head.position) * 100f:0} cm from his head, {-view.forward.y:0.00} down");
            for (int i = 0; i < bag.Things.Count; i++)
            {
                bag.LookAt(i);
                yield return Pass(.7f);
                if (i < 3) Shoot("fire");
                for (float t = 0f; bag.Written == "" && t < 3f; t += Time.unscaledDeltaTime) yield return null; // the fire keeps the time of the clock
                yield return null;
                if (bag.Looks == null) Check(false, bag.Things[i].What + ": nothing under the pointer. " + bag.Tells);
                if (!bag.IsOpen) yield break;
                Belonging one = bag.Things[i];
                Vector3 screen = Camera.main.WorldToViewportPoint(bag.LiesAt);
                Check(bag.Looks == one, $"{one.What}: the pointer is on {bag.Looks?.What.ToString() ?? "nothing"}. {one.Looks.Name}: {one.Looks.Words}");
                Check(screen.x > .03f && screen.x < .97f && screen.y > .12f && screen.y < .97f, $"it is seen, at {screen.x:0.00} {screen.y:0.00}");
                Check(bag.SeenAt(i) == one.Shown && bag.Written == one.Looks.Name + ": " + one.Looks.Words, $"{bag.SeenAt(i)} of {one.All} are seen, the small scroll tells: {bag.Written} {bag.Unrolled:0.00}");
                Shoot("looks_" + one.What);
                yield return null;
            }
            Vector3 low = bag.Middle + Self.transform.forward * 1.1f + Self.transform.right * .7f + Vector3.up * .75f;
            Snap("from_ahead", low, bag.Middle + Vector3.up * .25f, 46f);
            bag.LookAt(0);
            yield return Pass(.2f);
            Vector2 was = bag.Pointer;
            Next = new PlayerIntent { Look = new Vector2(-2f, 0f) };
            yield return Pass(.12f);
            Next = default;
            yield return null;
            Check(bag.Pointer.x < was.x - .03f, "the pointer goes with the mouse");
            for (int i = 0; i < 90; i++) { Next = new PlayerIntent { Look = new Vector2(-2f, 0f) }; yield return null; }
            Next = default;
            yield return null;
            Check(bag.Looks == null, "beside the mat it points at nothing");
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
                Check(scroll.ShowsHim == ScrollView.Can(scroll.Looks), $"{name}: he {(scroll.ShowsHim ? "is seen behind it" : "is not seen")}");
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
                yield return Opens("before_a_wall", bag.Things.Count);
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
            int himself = 0;
            float least = 1f;
            int shakes = 0;
            for (; bag.Going && !bag.IsOpen && t < 11f; t += Step)
            {
                float shook = Shakes();
                if (t > 2.8f && shook > .5f) shakes++; // a fold that settles once is no trembling
                if (bag.SeesHimself) himself++;
                least = Mathf.Min(least, bag.LooksAhead);
                float took = Time.unscaledDeltaTime * 1000f;
                if (took > 25f) late++;
                if (took > longest) (longest, at) = (took, t);
                if (t >= shot) { shot += .4f; Snap(name + "_opens", bag.Middle + Self.transform.forward * 1.5f + Self.transform.right * 1.2f + Vector3.up * .9f, bag.Middle - Self.transform.forward * .25f + Vector3.up * .35f, 44f); }
                else if (t >= seen) { seen += t > .6f && t < 3.4f ? .12f : .4f; Shoot(name + "_seen"); } // and as the player sees it, the corners falling apart closely
                yield return null;
            }
            Check(shakes < 20, $"his skirt does not tremble while he opens it: it turns back in {shakes} frames");
            Check(himself == 0, $"his own face is before his eyes in {himself} frames");
            Check(least > .20f, $"the picture always looks ahead, never down on it: {least:0.00} at least");
            Check(bag.IsOpen, $"{name}: open after {t:0.0} s");
            if (AsPlayed) Check(late < 4, $"{late} late frames meanwhile, the longest {longest:0} ms after {at:0.0} s");
            Check(bag.Things.Count == things, $"{bag.Things.Count} things lie there");
            Check(Vector3.Distance(stood, Self.transform.position) < .25f, "he stays where he was");
            yield return Pass(1.2f);
            Shoot(name + "_open");
            yield return null;
            Shakes(); // where it is now
            for (int i = 0; i < _stood.Length; i++) _stood[i] = _were[i];
            float moved = 0f;
            for (t = 0f; t < 1.2f; t += Step)
            {
                yield return null;
                Shakes();
                for (int i = 0; i < _stood.Length; i++) moved = Mathf.Max(moved, Vector3.Distance(_stood[i], _were[i]) * 1000f);
            }
            Check(moved < 2f, $"and lies still while he looks: {moved:0.00} mm");
        }

        private Vector3[] _were, _went, _stood;

        /// <summary>By how many millimetres a knot of the skirt turned back or leapt within this frame.</summary>
        private float Shakes()
        {
            var knots = Self.GetComponent<HangingCloth>().Knots;
            _were ??= new Vector3[knots.Count];
            _went ??= new Vector3[knots.Count];
            _stood ??= new Vector3[knots.Count];
            float most = 0f;
            for (int i = 0; i < _were.Length; i++)
            {
                Vector3 now = knots[i].position, goes = now - _were[i];
                float back = Vector3.Dot(goes, _went[i]) < 0f ? Mathf.Min(goes.magnitude, _went[i].magnitude) * 1000f : 0f;
                most = Mathf.Max(most, back);
                (_were[i], _went[i]) = (now, goes);
            }
            return most;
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
