using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>Photographs every shape of our trees side by side in the clearing, in the light of the game.</summary>
    public static class TreeSheet
    {
        [MenuItem("Game/Photograph Trees")]
        public static void Run()
        {
            var photographer = new Photographer("TestResults/Trees");
            Vector3 eye = Photographer.Ground(new Vector3(4f, 0f, -12f)) + Vector3.up * 1.7f, middle = Photographer.Ground(new Vector3(6f, 0f, 9f));
            foreach (LODGroup thing in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None))
                if (Vector3.Distance(thing.transform.position, Vector3.Lerp(eye, middle, .6f)) < 17f) thing.gameObject.SetActive(false);
            foreach (string[] kind in new[] { PrefabSetup.Pines, PrefabSetup.Maples })
            {
                var trees = new GameObject[kind.Length];
                for (int i = 0; i < kind.Length; i++) trees[i] = Stand(kind[i], middle + Vector3.right * ((i - 1) * 9f));
                string name = kind[0].TrimEnd('0');
                Vector3 second = trees[1].transform.position;
                photographer.Shoot($"{name}_shapes", eye, middle + Vector3.up * 4.6f);
                photographer.Shoot($"{name}_close", Photographer.Ground(second + new Vector3(-2.5f, 0f, -7f)) + Vector3.up * 1.7f, second + Vector3.up * 4f);
                foreach (GameObject tree in trees) Object.DestroyImmediate(tree);
            }
        }

        private static GameObject Stand(string prefab, Vector3 at) =>
            Object.Instantiate(Paths.Load<GameObject>($"{Paths.Prefabs}/{prefab}.prefab"), Photographer.Ground(at), Quaternion.Euler(0f, 30f, 0f));
    }
}
