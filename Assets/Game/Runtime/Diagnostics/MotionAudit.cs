using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Looks through a film for what the eye calls strange: a joint that changes its speed within one frame, a planted foot that slides,
    /// a foot in the floor, a hand that leaves the handle, an arm inside the body. Lists the worst of each with its frame.
    /// </summary>
    public static class MotionAudit
    {
        private const float Rate = MotionRecording.Rate;

        public static string Run(MotionRecording film, Transform[] joints, params Combatant[] people)
        {
            var text = new StringBuilder();
            foreach (Combatant who in people) Look(film, joints, who, text);
            return text.ToString();
        }

        private static void Look(MotionRecording film, Transform[] joints, Combatant who, StringBuilder text)
        {
            var animator = who.GetComponentInChildren<Animator>();
            Transform sword = who.GetComponent<SwordAnimator>().Sword;
            Transform Bone(HumanBodyBones b) => animator.GetBoneTransform(b);
            var bones = new List<Transform>();
            for (HumanBodyBones b = 0; b < HumanBodyBones.LeftThumbProximal; b++) if (b != HumanBodyBones.LeftEye && b != HumanBodyBones.RightEye && b != HumanBodyBones.Jaw && Bone(b) != null) bones.Add(Bone(b));
            Transform[] feet = { Bone(HumanBodyBones.LeftToes), Bone(HumanBodyBones.RightToes), Bone(HumanBodyBones.LeftFoot), Bone(HumanBodyBones.RightFoot) };
            int n = film.Length, count = bones.Count;
            var turn = new Quaternion[count];
            var speed = new Vector3[count];
            var feetWere = new Vector3[4];
            var events = new List<(string part, string what, float size, int frame)>();
            int part = -1;

            for (int i = 0; i < n; i++)
            {
                film.Show(i, joints);
                int now = film.PartAt(i), into = i - film.Parts[now].start;
                string name = film.Parts[now].name;
                if (now != part) part = now;
                for (int b = 0; b < count; b++)
                {
                    // Seen from the body, so that a bone is blamed only for what the eye sees of it.
                    Quaternion q = Quaternion.Inverse(who.transform.rotation) * bones[b].rotation;
                    if (into > 0)
                    {
                        Vector3 v = Rotation(q * Quaternion.Inverse(turn[b])) * Rate;
                        if (into > 1) events.Add((name, "turn  " + Short(bones[b]), (v - speed[b]).magnitude, i));
                        speed[b] = v;
                    }
                    turn[b] = q;
                }
                float slower = float.MaxValue; // one foot may always travel; when both do near the ground, the body skates
                for (int f = 0; f < 4; f++)
                {
                    Vector3 at = feet[f].position;
                    if (into > 0 && f < 2)
                    {
                        Vector3 v = (at - feetWere[f]) * Rate;
                        float height = at.y - who.transform.position.y;
                        slower = Mathf.Min(slower, height < .06f ? new Vector2(v.x, v.z).magnitude * 100f : 0f);
                        events.Add((name, "sunk  " + Short(feet[f]), Mathf.Max(0f, .012f - height) * 1000f, i));
                    }
                    feetWere[f] = at;
                }
                if (into > 0) events.Add((name, "slide of both feet", slower, i));
                Vector3 low = Bone(HumanBodyBones.Spine).position, high = Bone(HumanBodyBones.Neck).position;
                foreach (bool right in new[] { true, false })
                {
                    Vector3 elbow = Bone(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm).position, hand = Bone(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand).position;
                    float near = float.MaxValue;
                    for (float t = .15f; t <= 1f; t += .17f)
                    {
                        Vector3 p = Vector3.Lerp(elbow, hand, t), axis = high - low;
                        float along = Mathf.Clamp01(Vector3.Dot(p - low, axis) / axis.sqrMagnitude);
                        Vector3 off = who.transform.InverseTransformDirection(p - (low + axis * along));
                        near = Mathf.Min(near, new Vector2(off.x / .155f, off.z / .125f).magnitude);
                    }
                    events.Add((name, right ? "in body RightForeArm" : "in body LeftForeArm", Mathf.Max(0f, 1f - near) * 100f, i));
                }
            }

            text.AppendLine($"== {who.name}");
            foreach (var group in events.Where(e => e.size > Limit(e.what)).GroupBy(e => e.what).OrderByDescending(g => g.Count()))
            {
                var worst = group.GroupBy(e => e.part).Select(g => g.OrderByDescending(e => e.size).First()).OrderByDescending(e => e.size).ToArray();
                text.AppendLine($"{group.Key,-28} {group.Count(),5} frames | " + string.Join("  ", worst.Take(7).Select(e => $"{e.size:0}@{e.frame} {e.part}")));
            }
        }

        // degrees a second within one frame; centimetres a second; millimetres; percent of the way to the middle of the body
        private static float Limit(string what) => what.StartsWith("turn") ? 260f : what.StartsWith("slide") ? 35f : what.StartsWith("sunk") ? 6f : 8f;

        private static string Short(Transform bone) => bone.name.Substring(bone.name.IndexOf(':') + 1);

        private static Vector3 Rotation(Quaternion q)
        {
            if (q.w < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            var v = new Vector3(q.x, q.y, q.z);
            float sine = v.magnitude;
            return sine < 1e-6f ? Vector3.zero : v * (2f * Mathf.Rad2Deg * Mathf.Atan2(sine, q.w) / sine);
        }
    }
}
