using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>Photographs the farmhouse where it stands: from the path, from every side, and room by room.</summary>
    public static class HouseSheet
    {
        [MenuItem("Game/Photograph House")]
        public static void Run()
        {
            var photographer = new Photographer("TestResults/House", 60f);
            Transform house = GameObject.Find("Minka").transform;
            // Places are given as in make_house.py: x along the front, y into the house, z up.
            Vector3 At(float x, float y, float z) => house.TransformPoint(new Vector3(-x, z, -y));
            photographer.Shoot("1_front", At(-6f, -12f, 1.7f), At(0f, 0f, 2.9f));
            photographer.Shoot("2_veranda", At(5.6f, -6.2f, 1.7f), At(-1f, -2f, 1.8f));
            photographer.Shoot("3_way_in", At(-4.4f, -6.4f, 1.6f), At(-2.2f, 0f, 1.5f));
            photographer.Shoot("4_back", At(9.5f, 10f, 2f), At(0f, 0f, 2.9f));
            photographer.Shoot("5_kitchen", At(-2.2f, -2.2f, 1.7f), At(-3.6f, 2.4f, 1.2f));
            photographer.Shoot("6_hearth", At(-4.6f, -1.9f, 1.75f), At(1.2f, .5f, 1.2f));
            photographer.Shoot("7_mats", At(2.1f, -.7f, 1.9f), At(4.7f, 2.2f, 1.2f));
            photographer.Shoot("8_roof_from_inside", At(1.4f, -2.2f, 1.6f), At(-1.6f, 1.2f, 3.6f));
        }
    }
}
