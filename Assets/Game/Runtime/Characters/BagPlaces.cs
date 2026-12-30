using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Where everything lies that can ever be in Ren's bag, laid out as if it were full of all of it: so it is tidy with one thing and with everything. Metres, as he sees it, for a body of size 1.
    /// A few small things stay in the middle of the cloth, clear of its folds; the rest lies on the mat at its right, near to him what his hands lay there; the arrows go straight away from him and out over the far edge of the mat.
    /// </summary>
    public static class BagPlaces
    {
        public readonly struct Spot
        {
            public Spot(Belongs what, bool inTheCloth, float x, float z, float wide, float deep, float turned) =>
                (What, InTheCloth, At, On, Turned) = (what, inTheCloth, new Vector3(x, 0f, z), new Rect(x - wide * .5f, z - deep * .5f, wide, deep), turned);

            public Belongs What { get; }
            public bool InTheCloth { get; }
            public Vector3 At { get; }
            /// <summary>The ground it takes up when there are as many as are ever shown.</summary>
            public Rect On { get; }
            public float Turned { get; }
        }

        private static readonly Spot[] Spots =
        {
            new Spot(Belongs.Scroll, false, .285f, .430f, .10f, .30f, 90f),
            new Spot(Belongs.Coins, true, -.130f, .430f, .22f, .178f, 0f),
            new Spot(Belongs.Comb, true, .020f, .600f, .097f, .050f, 0f),
            new Spot(Belongs.Sandal, false, .285f, .695f, .102f, .192f, 180f),
            new Spot(Belongs.Map, false, .640f, .328f, .170f, .115f, 180f),
            new Spot(Belongs.Fangs, true, .035f, .500f, .100f, .080f, 0f),
            new Spot(Belongs.Meat, true, -.130f, .605f, .156f, .156f, 0f),
            new Spot(Belongs.WolfPelts, false, .700f, .482f, .280f, .180f, 180f),
            new Spot(Belongs.BearPelts, false, .700f, .702f, .362f, .240f, 180f),
            new Spot(Belongs.OldKnife, false, .455f, .400f, .030f, .232f, 180f),
            new Spot(Belongs.HunterKnife, false, .500f, .425f, .044f, .302f, 180f),
            new Spot(Belongs.Arrows, false, .386f, .735f, .082f, .900f, 0f),
        };

        public static IReadOnlyList<Spot> All => Spots;
        public static Spot Of(Belongs what) => Spots[(int)what];

        /// <summary>One of a pile, from the middle of its place: beside each other as long as there is room, then on each other. No two lie quite alike.</summary>
        public static (Vector3 At, float Turned) InThePile(Belongs what, int i)
        {
            float odd = Mathf.Sin(i * 2.4f + 1f);
            switch (what)
            {
                case Belongs.WolfPelts: return (new Vector3(.004f * odd, i * .0255f, .003f * Mathf.Sin(i * 4.1f)), 2.6f * odd);
                case Belongs.BearPelts: return (new Vector3(.005f * odd, i * .0335f, .004f * Mathf.Sin(i * 4.1f)), 2.2f * odd);
                case Belongs.Fangs: return (new Vector3((i - 1) * .034f, 0f, .002f * odd), 5f * odd);
                case Belongs.Meat: return (i < 2 ? new Vector3(i * .078f - .039f, 0f, 0f) : new Vector3(.002f, .034f, 0f), 3f * odd);
                case Belongs.Coins: // a string is longer to one side of its middle
                    return i switch { 0 => (new Vector3(-.050f, 0f, -.032f), 0f), 1 => (new Vector3(.050f, 0f, .032f), 180f), 2 => (new Vector3(-.036f, .021f, .024f), 8f), _ => (new Vector3(.036f, .021f, -.024f), 188f) };
                case Belongs.Arrows: return (new Vector3((i < 5 ? i - 2 : i - 6.5f) * .013f, i < 5 ? .008f : .019f, .010f * odd), 0f);
                default: return (Vector3.zero, 0f);
            }
        }
    }
}
