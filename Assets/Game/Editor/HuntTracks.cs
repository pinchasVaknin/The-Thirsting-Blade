using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.EditorTools
{
    /// <summary>What the hunter left behind him in the wood (<see cref="CedarRoad.HunterTracks"/>): the prints of his sandals, then those of the bear beside and over them, at the end drops of blood.</summary>
    public static class HuntTracks
    {
        private const float Above = .028f, Bleeds = .72f;

        public static void Place(Func<float, float, Vector3> ground)
        {
            Vector2 On(float part) { (float x, float z) = CedarRoad.OnTracks(part); return new Vector2(x, z); }
            float length = 0f;
            for (int i = 1; i < CedarRoad.HunterTracks.Length; i++) length += Vector2.Distance(new Vector2(CedarRoad.HunterTracks[i - 1].X, CedarRoad.HunterTracks[i - 1].Z), new Vector2(CedarRoad.HunterTracks[i].X, CedarRoad.HunterTracks[i].Z));
            var prints = new Patches(ground);
            var blood = new Patches(ground);
            var chance = new System.Random(71);
            float Any(float from, float to) => Mathf.Lerp(from, to, (float)chance.NextDouble());

            void Along(float s, out Vector2 at, out Vector2 ahead, out Vector2 side)
            {
                at = On(s / length);
                ahead = (On((s + .8f) / length) - On((s - .8f) / length)).normalized; // round the corners
                side = new Vector2(ahead.y, -ahead.x);
            }
            int step = 0;
            for (float s = .3f; s < length - 1f; s += .74f, step++)
            {
                Along(s, out Vector2 at, out Vector2 ahead, out Vector2 side);
                prints.Oval(at + side * ((step % 2 == 0 ? .10f : -.10f) + Any(-.02f, .02f)), ahead, .050f, .130f);
                if (s < length * Bleeds) continue;
                for (int i = 0; i < 3; i++) if (chance.NextDouble() < .6) blood.Oval(at + side * Any(-.25f, .3f) + ahead * Any(-.3f, .3f), ahead, Any(.015f, .05f), Any(.02f, .07f));
            }
            // A bear sets the hind foot nearly into the print of the fore one: broad pads, five toes, long claws.
            step = 0;
            for (float s = length * CedarRoad.BearFollows; s < length - 1f; s += .62f, step++)
            {
                Along(s, out Vector2 at, out Vector2 ahead, out Vector2 side);
                bool hind = step % 4 >= 2;
                Vector2 pad = at + side * ((step % 2 == 0 ? .24f : -.24f) + .12f * Mathf.Sin(s * .5f));
                prints.Oval(pad - ahead * (hind ? .04f : 0f), ahead, .105f, hind ? .155f : .085f);
                for (int toe = 0; toe < 5; toe++)
                {
                    float across = (toe - 2) * .050f;
                    Vector2 tip = pad + side * across + ahead * ((hind ? .15f : .125f) - Mathf.Abs(across) * .35f);
                    prints.Oval(tip, ahead, .022f, .028f);
                    prints.Oval(tip + ahead * .065f, ahead, .006f, .022f);
                }
            }
            prints.Lies("HunterPrints", "print");
            blood.Lies("HunterBlood", "blood_on_ground");
        }

        /// <summary>Flat patches that lie on the land.</summary>
        private sealed class Patches
        {
            private readonly Func<float, float, Vector3> _ground;
            private readonly List<Vector3> _points = new List<Vector3>();
            private readonly List<Vector3> _normals = new List<Vector3>();
            private readonly List<Vector2> _uvs = new List<Vector2>();
            private readonly List<int> _faces = new List<int>();

            public Patches(Func<float, float, Vector3> ground) => _ground = ground;

            public void Oval(Vector2 middle, Vector2 ahead, float wide, float far)
            {
                const int n = 9;
                Vector2 side = new Vector2(ahead.y, -ahead.x);
                int from = _points.Count;
                Point(middle);
                for (int k = 0; k < n; k++)
                {
                    float a = k * 2f * Mathf.PI / n;
                    Point(middle + side * (Mathf.Cos(a) * wide) + ahead * (Mathf.Sin(a) * far));
                    _faces.AddRange(new[] { from, from + 1 + (k + 1) % n, from + 1 + k });
                }
            }

            private void Point(Vector2 p)
            {
                _points.Add(_ground(p.x, p.y) + Vector3.up * Above);
                _normals.Add(Vector3.Cross(_ground(p.x, p.y + .2f) - _ground(p.x, p.y - .2f), _ground(p.x + .2f, p.y) - _ground(p.x - .2f, p.y)).normalized);
                _uvs.Add(p * .8f);
            }

            public void Lies(string name, string material)
            {
                for (int i = 0; i < _faces.Count; i += 3) // every face looks up
                    if (Vector3.Cross(_points[_faces[i + 1]] - _points[_faces[i]], _points[_faces[i + 2]] - _points[_faces[i]]).y < 0f) (_faces[i + 1], _faces[i + 2]) = (_faces[i + 2], _faces[i + 1]);
                var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(_points);
                mesh.SetNormals(_normals.Select(v => v.y < 0f ? -v : v).ToList());
                mesh.SetUVs(0, _uvs);
                mesh.SetColors(_points.ConvertAll(_ => new Color(1f, 0f, 0f, 1f))); // the light Built.shader reads: open sky, no moss, no fire
                mesh.SetTriangles(_faces, 0);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                var print = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                print.GetComponent<MeshFilter>().sharedMesh = Paths.Save(mesh, $"{Paths.Models}/{name}.asset");
                var look = print.GetComponent<MeshRenderer>();
                look.sharedMaterial = ArtSetup.Material(material);
                look.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}
