using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// The skirts of all people are worked out at the same time, each on a processor core of its own, while the rest of the frame goes on.
    /// Here, after everything else and before the picture is drawn, their results are put on the bones.
    /// </summary>
    [DefaultExecutionOrder(30000)]
    internal sealed class ClothEnd : MonoBehaviour
    {
        private static readonly List<HangingCloth> Waiting = new List<HangingCloth>(16);

        public static void Await(HangingCloth cloth) => Waiting.Add(cloth);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Begin()
        {
            Waiting.Clear();
            var end = new GameObject("Cloth end") { hideFlags = HideFlags.HideAndDontSave };
            end.AddComponent<ClothEnd>();
            DontDestroyOnLoad(end);
        }

        private void LateUpdate()
        {
            for (int i = 0; i < Waiting.Count; i++) Waiting[i].Finish();
            Waiting.Clear();
        }
    }
}
