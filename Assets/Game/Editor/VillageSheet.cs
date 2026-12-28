using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>Photographs the village as someone sees it who walks through it, every house, and all of it from above.</summary>
    public static class VillageSheet
    {
        [MenuItem("Game/Photograph Village")]
        public static void Run()
        {
            var photographer = new Photographer("TestResults/Village", 60f);
            Vector3 Eye(float x, float z, float up = 1.7f) => Photographer.Ground(new Vector3(x, 0f, z)) + Vector3.up * up;
            photographer.Shoot("01_from_above", Eye(-8f, 14f, 24f), Eye(-6f, 48f, 0f));
            photographer.Shoot("02_gate", Eye(-7.2f, 25.5f), Eye(-8.2f, 40f, 2f));
            photographer.Shoot("03_square", Eye(-7.6f, 41.5f), Eye(-11f, 57f, 2.2f));
            photographer.Shoot("04_street_west", Eye(-12f, 44.6f), Eye(-32f, 48f, 1.8f));
            photographer.Shoot("05_street_east", Eye(-4f, 43f), Eye(18f, 43f, 2.2f));
            photographer.Shoot("06_field", Eye(1f, 36.5f, 2.2f), Eye(14f, 25f, .5f));
            photographer.Shoot("07_street_back", Eye(-40f, 46.4f), Eye(-18f, 44f, 1.8f));
            // Places are given as in make_village.py: x along the front, y into the house, z up.
            void House(string name, string picture, Vector3 eye, Vector3 at)
            {
                Transform house = GameObject.Find(name).transform;
                photographer.Shoot(picture, house.TransformPoint(new Vector3(-eye.x, eye.z, -eye.y)), house.TransformPoint(new Vector3(-at.x, at.z, -at.y)));
            }
            House("Shop", "10_shop", new Vector3(-3.6f, -8.5f, 1.7f), new Vector3(0f, 0f, 2f));
            House("Shop", "11_shop_inside", new Vector3(-2.9f, -2.2f, 1.7f), new Vector3(1.4f, 1.6f, 1f));
            House("Smithy", "12_smithy", new Vector3(-2.5f, -7.5f, 1.7f), new Vector3(0f, 0f, 1.7f));
            House("Smithy", "13_smithy_inside", new Vector3(-1.5f, -2.4f, 1.7f), new Vector3(.5f, 2f, 1.1f));
            House("Storehouse", "14_storehouse", new Vector3(-4f, -8.5f, 1.7f), new Vector3(0f, 0f, 2.4f));
            House("PracticeHouse", "17_practice", new Vector3(-3.6f, -7f, 1.7f), new Vector3(0f, 0f, 1.5f));
            House("PracticeHouse", "18_practice_inside", new Vector3(-1.6f, -2.6f, 1.7f), new Vector3(.8f, 2.5f, 1.4f));
            House("Barn", "15_barn", new Vector3(-3.6f, -7f, 1.7f), new Vector3(0f, 0f, 1.6f));
            House("Cottage0", "16_cottage", new Vector3(-3f, -10f, 1.7f), new Vector3(0f, 0f, 2.7f));
            House("Cottage0", "17_cottage_inside", new Vector3(-1.4f, -1.9f, 1.7f), new Vector3(2.2f, .8f, 1.1f));
            House("Cottage1", "18_old_cottage", new Vector3(4f, -9.5f, 1.7f), new Vector3(0f, 0f, 2.7f));
            House("Well", "19_well", new Vector3(-2.4f, -3.6f, 1.6f), new Vector3(0f, 0f, 1.3f));
        }
    }
}
