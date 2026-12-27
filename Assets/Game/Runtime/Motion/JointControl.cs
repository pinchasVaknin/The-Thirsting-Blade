using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// One way in which a real joint moves: an elbow has one, a wrist two, a shoulder three. The palm is turned by the forearm,
    /// so that belongs to the hand here although its bone is the one above.
    /// </summary>
    public sealed class JointControl
    {
        public readonly BodyPart Part;
        public readonly int Axis;
        public readonly string Name, Low, High;
        /// <summary>What is shown is <c>Zero + Sign * angle</c>; the same number means the same pose on both sides of the body.</summary>
        public readonly float Zero, Sign;

        private JointControl(BodyPart part, int axis, string name, string low, string high, float zero, float sign)
        {
            Part = part; Axis = axis; Name = name; Low = low; High = high; Zero = zero; Sign = sign;
        }

        private static readonly JointControl[][] All = Make();

        public static JointControl[] Of(BodyPart part) => All[(int)part];

        private static JointControl[][] Make()
        {
            const int x = 0, y = 1, z = 2;
            var all = new JointControl[Movements.AllParts][];
            for (BodyPart p = 0; (int)p < Movements.AllParts; p++)
            {
                bool left = Movements.IsLeft(p);
                var list = new List<JointControl>();
                // On the left side everything about the upright and the forward axis is mirrored.
                void Add(int axis, string name, string low, string high, float zero = 0f, bool turned = false, BodyPart? other = null) =>
                    list.Add(new JointControl(other ?? p, axis, name, low, high, zero, (turned ? -1f : 1f) * (left && axis != x ? -1f : 1f)));

                if (p >= BodyPart.RightThumb1)
                {
                    int joint = ((int)p - (int)BodyPart.RightThumb1) % 3;
                    bool thumb = ((int)p - (int)BodyPart.RightThumb1) % 15 < 3;
                    Add(z, "Bend", "open", "closed", 0f, true);
                    if (joint == 0) Add(y, "Spread", thumb ? "in" : "back", thumb ? "out" : "front", 0f, true);
                    if (joint == 0 && thumb) Add(x, "Roll", "", "");
                }
                else switch (p)
                {
                    case BodyPart.RightShoulder: case BodyPart.LeftShoulder:
                        Add(z, "Up / down", "down", "up"); Add(y, "Forward / back", "back", "forward", 0f, true); break;
                    case BodyPart.RightUpperArm: case BodyPart.LeftUpperArm:
                        Add(z, "Raise", "down", "up"); Add(y, "Forward / back", "back", "forward", 0f, true); Add(x, "Roll the arm", "in", "out", 0f, true); break;
                    case BodyPart.RightLowerArm: case BodyPart.LeftLowerArm:
                        Add(y, "Open / close", "closed", "straight", 180f); break;
                    case BodyPart.RightHand: case BodyPart.LeftHand:
                        Add(z, "Bend the wrist", "palm", "back"); Add(y, "Tilt sideways", "thumb", "little finger");
                        Add(x, "Turn the palm", "down", "up", 0f, true, p - 1); break;
                    case BodyPart.RightUpperLeg: case BodyPart.LeftUpperLeg:
                        Add(x, "Forward / back", "back", "forward", 0f, true); Add(z, "Sideways", "in", "out"); Add(y, "Roll the leg", "in", "out"); break;
                    case BodyPart.RightLowerLeg: case BodyPart.LeftLowerLeg:
                        Add(x, "Open / close", "closed", "straight", 180f, true); break;
                    case BodyPart.RightFoot: case BodyPart.LeftFoot:
                        Add(x, "Toes", "up", "down"); Add(z, "Tilt", "in", "out"); Add(y, "Turn", "in", "out"); break;
                    default:
                        Add(x, "Bend", "back", "forward"); Add(z, "Lean sideways", "right", "left"); Add(y, "Turn", "left", "right"); break;
                }
                all[(int)p] = list.ToArray();
            }
            return all;
        }
    }
}
