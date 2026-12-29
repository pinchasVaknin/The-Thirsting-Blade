using UnityEngine;

namespace Game
{
    /// <summary>A tree thick enough to hide a man from whoever stands at a place: where he stands behind it, and where he steps out.</summary>
    public struct Hideout
    {
        private const float Thick = .34f, Breath = .62f;

        private static readonly Collider[] Found = new Collider[256];

        /// <summary>The middle of the trunk on the ground, and how thick it is.</summary>
        public Vector3 Trunk;
        public float Radius;
        /// <summary>Behind it; beside it, still hidden; in the open.</summary>
        public Vector3 Behind, Corner, Out;
        /// <summary>To which side he steps out, seen from the tree, flat.</summary>
        public Vector3 Side;

        /// <param name="from">From here he must not be seen, and here he looks when he has stepped out: nothing stands between.</param>
        /// <param name="towards">Which way the tree shall be, and how many degrees it may be off.</param>
        /// <param name="ideal">So far away, metres; not nearer than <paramref name="nearest"/>.</param>
        /// <param name="goal">Where he goes afterwards, on a free way; null when he stays.</param>
        /// <param name="rather">The side he shall step to if there is a choice; zero for none.</param>
        public static bool Find(Vector3 from, Vector3 towards, float within, float nearest, float ideal, float farthest, Vector3? goal, Vector3 rather, out Hideout best)
        {
            best = default;
            float least = float.MaxValue;
            int count = Physics.OverlapSphereNonAlloc(from, farthest, Found, Layers.Scenery, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!(Found[i] is CapsuleCollider trunk) || trunk.direction != 1) continue;
                float size = trunk.transform.lossyScale.x, radius = trunk.radius * size;
                if (radius < Thick || trunk.height * size < 3f) continue;
                Vector3 middle = trunk.transform.position, to = Flat(middle - from);
                float far = to.magnitude, off = Vector3.Angle(to, towards);
                if (far < nearest || far > farthest || off > within) continue;
                to /= far;
                foreach (int hand in new[] { -1, 1 })
                {
                    Vector3 side = Vector3.Cross(Vector3.up, to) * hand;
                    var one = new Hideout
                    {
                        Trunk = middle, Radius = radius, Side = side, Behind = RoadTrap.Feet(middle + to * (radius + .40f) - side * .10f),
                        Corner = RoadTrap.Feet(middle + to * (radius + .20f) + side * (radius + Breath)), Out = RoadTrap.Feet(middle - to * .25f + side * (radius + Breath))
                    };
                    if (!Stands(one.Behind) || !Stands(one.Corner) || !Stands(one.Out) || Mathf.Abs(one.Out.y - from.y) > 3f) continue;
                    if (Physics.Linecast(one.Out + Vector3.up * 1.4f, from + Vector3.up * 1.4f, Layers.Scenery, QueryTriggerInteraction.Ignore)) continue;
                    float cost = Mathf.Abs(far - ideal) * .25f + off * .04f + (rather == Vector3.zero || Vector3.Dot(side, rather) > 0f ? 0f : 1.2f);
                    if (goal.HasValue)
                    {
                        Vector3 way = goal.Value - one.Out;
                        if (Physics.SphereCast(one.Out + Vector3.up * .9f, .3f, way.normalized, out _, way.magnitude, Layers.Scenery, QueryTriggerInteraction.Ignore)) continue;
                        cost += way.magnitude * .5f;
                    }
                    if (cost < least) (least, best) = (cost, one);
                }
            }
            return least < float.MaxValue;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private static bool Stands(Vector3 at) => !Physics.CheckCapsule(at + Vector3.up * .75f, at + Vector3.up * 1.5f, .24f, Layers.Scenery, QueryTriggerInteraction.Ignore);

        /// <summary>One step of the way out from behind it: round the trunk, not through it.</summary>
        /// <param name="passed">Whether the corner is behind him; kept by whoever leads him.</param>
        /// <returns>True when he stands in the open.</returns>
        public bool StepOut(CharacterMotor motor, float speed, ref bool passed)
        {
            Vector3 left = Flat((passed ? Out : Corner) - motor.transform.position);
            if (!passed && left.magnitude < .15f) passed = true;
            bool there = passed && left.magnitude < .08f;
            motor.Move(there ? Vector3.zero : Vector3.ClampMagnitude(left.normalized * speed, passed ? Mathf.Max(.3f, left.magnitude * 4f) : speed));
            return there;
        }
    }
}
