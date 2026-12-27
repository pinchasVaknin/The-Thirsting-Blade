using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// "-pops folder": glides through forest and village at the height of a head, the same way at the same moments every time, and keeps every picture.
    /// "-finest" does it with everything in its finest version however far it is. Tools/compare_pops.py lays the two over each other: what differs
    /// from one picture to the next is a thing that was swapped before the eyes of the player.
    /// "-lod trees=1.5,houses=2,things=3" tries other distances (times as far as in the prefabs) without a build, "-fade 1.5" lets one version take so many seconds to dissolve into the next, "-nofade" swaps at once.
    /// "-ground error=4,texture=90,grass=60" does the same for the land: roughness of its shape, how far its fine textures reach, and its grass.
    /// All of them work with "-selfplay" too, to see what they cost.
    /// </summary>
    public sealed class PopWatch : MonoBehaviour
    {
        private const float Step = 1f / 30f, Pace = 3f;
        private const int Wide = 320, High = 180, Block = 10, Across = Wide / Block, Down = High / Block;

        [SerializeField] private PlayerController player;
        [SerializeField] private RegionStreamer streamer;
        [SerializeField] private CameraRig cameraRig;

        private string _folder;

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-pops");
            if (at < 0 || at + 1 >= args.Length) { enabled = false; return; }
            _folder = args[at + 1];
            Directory.CreateDirectory(_folder);
            StartCoroutine(Watch());
        }

        /// <summary>Other distances than those in the prefabs, if the command line asks for them.</summary>
        public static void Trial()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-lod");
            bool sudden = Array.IndexOf(args, "-nofade") >= 0;
            if (Array.IndexOf(args, "-finest") >= 0)
            {
                QualitySettings.lodBias = 1000f;
                Terrain land = Terrain.activeTerrain;
                (land.heightmapPixelError, land.basemapDistance, land.detailObjectDistance) = (1f, 500f, 120f);
            }
            int ground = Array.IndexOf(args, "-ground");
            if (ground >= 0)
            {
                Dictionary<string, float> asked = Values(args[ground + 1]);
                Terrain land = Terrain.activeTerrain;
                if (asked.TryGetValue("error", out float error)) land.heightmapPixelError = error;
                if (asked.TryGetValue("texture", out float texture)) land.basemapDistance = texture;
                if (asked.TryGetValue("grass", out float grass)) land.detailObjectDistance = grass;
            }
            int fade = Array.IndexOf(args, "-fade");
            if (fade >= 0) LODGroup.crossFadeAnimationDuration = float.Parse(args[fade + 1], CultureInfo.InvariantCulture);
            if (at < 0 && !sudden) return;
            Dictionary<string, float> further = at < 0 ? new Dictionary<string, float>() : Values(args[at + 1]);
            foreach (LODGroup group in FindObjectsByType<LODGroup>(FindObjectsSortMode.None))
            {
                if (sudden) group.fadeMode = LODFadeMode.None;
                if (!further.TryGetValue(KindOf(group), out float times)) continue;
                LOD[] lods = group.GetLODs();
                for (int i = 0; i + 1 < lods.Length; i++) lods[i].screenRelativeTransitionHeight = Mathf.Max(lods[i].screenRelativeTransitionHeight / times, lods[lods.Length - 1].screenRelativeTransitionHeight + .001f * (lods.Length - i));
                group.SetLODs(lods);
            }
        }

        private static Dictionary<string, float> Values(string list) =>
            list.Split(',').Select(p => p.Split('=')).ToDictionary(p => p[0], p => float.Parse(p[1], CultureInfo.InvariantCulture));

        private static string KindOf(LODGroup group)
        {
            string name = group.name;
            if (name.Contains("Pine") || name.Contains("Maple") || name.Contains("Oak") || name.Contains("Bamboo") && !name.Contains("Fence")) return "trees";
            return group.size > 5.5f && !name.Contains("Torii") ? "houses" : "things";
        }

        private IEnumerator Watch()
        {
            while (!streamer.Ready || !player.isActiveAndEnabled) yield return null;
            foreach (VillagerMind who in VillagerMind.All.ToArray()) who.gameObject.SetActive(false); // people move, and would be taken for something that leaps
            Trial();
            QualitySettings.vSyncCount = 0;
            Time.captureDeltaTime = Step;
            cameraRig.enabled = false;
            foreach (Renderer part in player.GetComponentsInChildren<Renderer>()) part.enabled = false;
            var small = new RenderTexture(Wide, High, 0);
            var middle = new RenderTexture(Wide * 2, High * 2, 0);
            var full = new RenderTexture(Screen.width, Screen.height, 0);
            var seen = new Texture2D(Wide, High, TextureFormat.RGB24, false);
            LODGroup[] things = FindObjectsByType<LODGroup>(FindObjectsSortMode.None);
            var end = new WaitForEndOfFrame();
            using var film = new FileStream(Path.Combine(_folder, "frames.raw"), FileMode.Create);
            var names = new StringBuilder();
            int frame = 0;
            // The wind blows by the clock: every run begins at the same moment.
            while (Time.time < 25f) yield return null;
            Time.captureDeltaTime = 30f - Time.time;
            yield return null;
            Time.captureDeltaTime = Step;
            foreach (List<Vector2> way in Ways())
            {
                names.AppendLine($"cut {frame}");
                float length = 0f;
                for (int i = 0; i + 1 < way.Count; i++) length += Vector2.Distance(way[i], way[i + 1]);
                // Stands a while first, until everything has faded to what belongs to the place.
                for (float gone = -Pace * 2f; gone < length - 1f; gone += Pace * Step)
                {
                    Look(way, Mathf.Max(0f, gone));
                    yield return end;
                    if (gone < -.2f) continue;
                    ScreenCapture.CaptureScreenshotIntoRenderTexture(full);
                    Graphics.Blit(full, middle);
                    Graphics.Blit(middle, small);
                    RenderTexture.active = small;
                    seen.ReadPixels(new Rect(0, 0, Wide, High), 0, 0, false);
                    RenderTexture.active = null;
                    film.Write(seen.GetRawTextureData());
                    if (frame++ % 15 == 0) names.AppendLine($"names {frame - 1} {string.Join(" ", Enumerable.Range(0, Across * Down).Select(b => Name(b, things)))}");
                }
            }
            File.WriteAllText(Path.Combine(_folder, "names.txt"), names.ToString());
            Application.Quit();
        }

        /// <summary>Up the path through the forest and the gate to the square; from there down one street, then the other.</summary>
        private static IEnumerable<List<Vector2>> Ways()
        {
            var path = new List<Vector2>();
            for (float z = 0f; z < 36f; z += 2f) path.Add(new Vector2(8f * Mathf.Sin((z + 68f) * .045f), z)); // ValeRegion.PathX
            path.AddRange(new[] { new Vector2(-7.9f, 38f), new Vector2(-8.6f, 42f), new Vector2(-9f, 47f) });
            yield return path;
            yield return new List<Vector2> { new Vector2(-9f, 46.5f), new Vector2(-17f, 45.4f), new Vector2(-25f, 45f), new Vector2(-34f, 46f), new Vector2(-45f, 45.5f) };
            yield return new List<Vector2> { new Vector2(-9f, 46f), new Vector2(-2f, 42.5f), new Vector2(5f, 38.5f), new Vector2(13f, 36.5f), new Vector2(22f, 37.5f), new Vector2(30f, 42.5f) };
        }

        private void Look(List<Vector2> way, float gone)
        {
            Vector2 at = On(way, gone), to = (On(way, gone + 9f) + On(way, gone + 6f) + On(way, gone + 12f)) / 3f - at;
            Terrain land = Terrain.activeTerrain;
            var place = new Vector3(at.x, 0f, at.y);
            // Height over a stretch of ground, so that the eye does not bob.
            float height = 0f;
            for (int i = -2; i <= 2; i++) { Vector2 p = On(way, gone + i * .7f); height += land.SampleHeight(new Vector3(p.x, 0f, p.y)) * .2f; }
            place.y = height + land.transform.position.y + 1.7f;
            cameraRig.transform.SetPositionAndRotation(place, Quaternion.LookRotation(new Vector3(to.x, -.03f * to.magnitude, to.y)));
            Camera eye = Camera.main;
            eye.transform.SetPositionAndRotation(cameraRig.transform.position, cameraRig.transform.rotation);
            eye.fieldOfView = 58f;
        }

        private static Vector2 On(List<Vector2> way, float gone)
        {
            for (int i = 0; i + 1 < way.Count; i++)
            {
                float length = Vector2.Distance(way[i], way[i + 1]);
                if (gone <= length || i + 2 == way.Count) return Vector2.LerpUnclamped(way[i], way[i + 1], gone / length);
                gone -= length;
            }
            return way[0];
        }

        /// <summary>The first thing behind a place in the picture.</summary>
        private static string Name(int block, LODGroup[] things)
        {
            Camera eye = Camera.main;
            Ray ray = eye.ViewportPointToRay(new Vector3((block % Across + .5f) / Across, 1f - (block / Across + .5f) / Down, 0f));
            string name = "ground";
            float best = 300f;
            foreach (LODGroup thing in things)
                foreach (LOD lod in thing.GetLODs().Take(1))
                    foreach (Renderer part in lod.renderers)
                        if (part != null && part.bounds.IntersectRay(ray, out float away) && away > .5f && away < best) { best = away; name = thing.name.Split(' ', '(')[0]; }
            return $"{name}:{best:0}";
        }
    }
}
