using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>A raised arm takes collarbone and shoulder blade along, and the flesh between trunk and arm goes half the way.</summary>
    public sealed class ShoulderTests
    {
        [Test]
        public void Shoulder_RisesWithTheArm_WithoutJumping([Values("Body", "Player", "Ronin")] string prefab, [Values(false, true)] bool right, [Values(0f, 45f, 90f)] float ahead)
        {
            GameObject person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{prefab}.prefab"));
            try
            {
                var animator = person.GetComponentInChildren<Animator>();
                var arm = new ArmRig(animator, right, new HumanJoints(animator));
                var twist = new TwistBones(animator);
                Transform upper = animator.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm), shoulder = upper.parent;
                Transform half = shoulder.Find(right ? "Half_RightArm" : "Half_LeftArm");
                Assert.IsNotNull(half, "the helper in the shoulder is missing");
                Vector3 sideways = Quaternion.Euler(0f, right ? -ahead : ahead, 0f) * (right ? Vector3.right : Vector3.left);
                float lowest = 0f, before = 0f;
                Quaternion last = Quaternion.identity;
                for (int degrees = 0; degrees <= 170; degrees += 5)
                {
                    Vector3 way = Quaternion.AngleAxis(degrees, Vector3.Cross(Vector3.down, sideways)) * Vector3.down;
                    arm.RelaxShoulder(4.5f);
                    arm.Hang(Quaternion.identity, way, way, .3f);
                    twist.Apply();
                    float height = upper.position.y;
                    if (degrees == 0) lowest = height;
                    else
                    {
                        Assert.GreaterOrEqual(height, before - .001f, $"the shoulder sinks while the arm rises, {degrees} degrees");
                        Assert.Less(Quaternion.Angle(shoulder.rotation, last), 4f, $"the shoulder jumps, {degrees} degrees");
                    }
                    before = height;
                    last = shoulder.rotation;
                }
                Assert.Greater(before - lowest, .05f, "the shoulder stays down while the arm is raised");
            }
            finally { Object.DestroyImmediate(person); }
        }
    }
}
