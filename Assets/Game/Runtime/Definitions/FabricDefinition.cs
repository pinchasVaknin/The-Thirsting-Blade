using UnityEngine;

namespace Game
{
    /// <summary>
    /// What a hanging garment is made of. The weight decides how it moves: the air pushes silk and heavy cotton alike,
    /// but the heavy cloth hardly gives way, so it swings slowly and little, while silk flies.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Fabric")]
    public sealed class FabricDefinition : ScriptableObject
    {
        [Tooltip("Kilograms per square metre, all layers together. Silk .06, linen .2, heavy cotton .55, a padded cloak .9.")]
        [Range(.03f, 1.5f)] public float weight = .55f;
        [Tooltip("How much the cloth resists bending. Low falls in small soft waves, high in few wide ones.")]
        [Range(0f, 600f)] public float stiffness = 380f;
        [Tooltip("How strongly pressed pleats close again.")]
        [Range(0f, 600f)] public float pleats = 180f;
        [Tooltip("How soon its own waves die: threads rub against each other.")]
        [Range(0f, 60f)] public float rub = 26f;
        [Tooltip("How much it goes along with the body, through what is worn beneath.")]
        [Range(0f, 8f)] public float calm = 6f;
        [Tooltip("Against the legs and the ground.")]
        [Range(0f, 1f)] public float friction = .35f;
        [Tooltip("How much of the push of a leg dies in the folds when the leg lets go. The rest throws the cloth.")]
        [Range(0f, 1f)] public float swallows = 1f;
        [Tooltip("How fast it falls; 1 is nature. A little more makes cloth look heavy, for our people step quicker than real ones.")]
        [Range(.5f, 2.5f)] public float fall = 2.2f;
    }
}
