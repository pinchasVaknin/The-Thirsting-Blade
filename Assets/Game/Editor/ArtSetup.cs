using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.EditorTools
{
    /// <summary>Import settings and materials. A material is named after the slot it fills in the model files.</summary>
    internal static class ArtSetup
    {
        private const float RunOffset = -34f, DuelWalkOffset = -41f;
        private static readonly string[] People = { "Body", "Samurai", "Wanderer", "Ronin", "Farmer", "Weaver", "Merchant", "Boy", "Smith", "Grandmother", "YoungRen", "Shigen", "BanditYoung", "BanditOld", "BanditBoss", "Burner", "GuardOld", "GuardYoung", "CampCook", "CampGuard", "CampArcher", "Daikichi", "Headman", "WellWoman", "Sawyer", "BlindWoman", "Girl", "OldRider", "Hunter", "FortSergeant", "FortLong", "FortHeavy", "FortKeeper", "FortGroom", "FortGambler", "FortDrinker", "FortWinner" };
        private static readonly string[] Textured = { "rock", "wood", "lacquer", "plaster", "thatch", "bamboo", "shoji", "tsuka", "steel", "bark_pine", "bark_maple", "bark_cedar" };

        public static void Apply()
        {
            ImportTextures();
            MakeMaterials();
            ImportModels();
        }

        public static Material Material(string name) => Paths.Load<Material>($"{Paths.Materials}/{name}.mat");

        private static void ImportTextures()
        {
            foreach (string path in Directory.GetFiles(Paths.Textures, "*.png").Select(p => p.Replace('\\', '/')))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                bool normal = path.EndsWith("_n.png");
                TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                bool leaves = IsLeaf(Path.GetFileNameWithoutExtension(path));
                bool map = path.EndsWith("_map.png"); // numbers, not a picture
                int size = map || path.Contains("/blade") ? 4096 : path.Contains("/paintings") ? 2048 : 1024; // the blade is seen from very near
                if (OnScreen(Path.GetFileNameWithoutExtension(path)))
                {
                    bool sprite = !path.Contains("/life") && !path.Contains("/chart");
                    type = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
                    if (importer.textureType == type && importer.alphaIsTransparency && importer.wrapMode == TextureWrapMode.Clamp) continue;
                    importer.textureType = type;
                    if (sprite) importer.spriteImportMode = SpriteImportMode.Single;
                    (importer.alphaIsTransparency, importer.mipmapEnabled, importer.wrapMode, importer.maxTextureSize) = (true, true, TextureWrapMode.Clamp, 2048);
                    importer.textureCompression = TextureImporterCompression.CompressedHQ;
                    importer.SaveAndReimport();
                    continue;
                }
                if (importer.textureType == type && importer.maxTextureSize == size && importer.mipMapsPreserveCoverage == leaves && importer.sRGBTexture == !(map || normal)) continue;
                importer.textureType = type;
                importer.maxTextureSize = size;
                importer.sRGBTexture = !(map || normal);
                importer.wrapMode = map ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                importer.anisoLevel = 4;
                importer.mipMapsPreserveCoverage = leaves;
                importer.alphaTestReferenceValue = .4f;
                bool numbers = path.EndsWith("/shards_map.png"); // between two numbers there is nothing
                importer.npotScale = numbers ? TextureImporterNPOTScale.None : TextureImporterNPOTScale.ToNearest;
                importer.filterMode = numbers ? FilterMode.Point : FilterMode.Bilinear;
                importer.mipmapEnabled = !numbers;
                importer.textureCompression = map ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
                importer.SaveAndReimport();
            }
        }

        private static void MakeMaterials()
        {
            foreach (string name in Textured) Lit(name, Color.white, name);
            Material("thatch").SetFloat("_Cull", (float)CullMode.Off); // hats and eaves are seen from below
            Material steel = Lit("steel", Color.white, "steel");
            steel.SetFloat("_Metallic", 1f);
            Lit("blade", Color.white, "blade").SetFloat("_Metallic", 1f);
            Material blood = Lit("wet_blood", new Color(.36f, .006f, .005f), null, .86f);
            blood.SetColor("_EmissionColor", new Color(.085f, .001f, .001f)); // light goes through thin threads of it
            blood.EnableKeyword("_EMISSION");
            Lit("iron", new Color(.10f, .10f, .11f), null, .55f, .9f);
            Lit("brass", new Color(.72f, .53f, .24f), null, .6f, 1f);
            Lit("saya", new Color(.035f, .03f, .035f), null, .72f);
            Lit("black", new Color(.045f, .045f, .05f), null, .35f);
            Glow("lantern_glow", new Color(1f, .62f, .25f), 3.2f);

            // People made by Tools/AssetPipeline/make_human.py on the shared body.
            foreach (string who in new[] { "Body", "Samurai", "Wanderer", "Farmer", "Weaver", "Merchant", "Boy", "Smith", "Grandmother", "YoungRen", "Shigen", "BanditYoung", "BanditOld", "BanditBoss", "Burner", "GuardOld", "GuardYoung", "CampCook", "CampGuard", "CampArcher", "Daikichi", "Headman", "WellWoman", "Sawyer", "BlindWoman", "Girl", "OldRider", "Hunter", "FortSergeant", "FortLong", "FortHeavy", "FortKeeper", "FortGroom", "FortGambler", "FortDrinker", "FortWinner" })
            {
                Lit(who + "_skin", Color.white, who + "_skin", .38f);
                Lit(who + "_eye", Color.white, who + "_eye", .85f);
                Strands(who + "_brow", .2f, .3f);
                if (who == "Body") continue;
                Strands(who + "_hair", .45f, .35f);
                Lit(who + "_sandal", new Color(.62f, .47f, .27f), "fabric", .15f);
            }
            // The weapons of the bandits, from the user's Tripo models: make_weapons.py. Steel shines, what is held does not.
            Lit("kanabo", Color.white, "kanabo", .34f, .25f);
            Lit("nodachi", Color.white, "nodachi", .30f, .2f);
            Lit("nodachi_steel", Color.white, "nodachi", .72f, .85f);
            Lit("naginata_wood", new Color(.36f, .20f, .13f), "timber", .42f);
            Lit("naginata_iron", new Color(.07f, .07f, .08f), null, .45f, .8f);
            Lit("naginata_steel", new Color(.62f, .64f, .67f), null, .80f, .9f);
            // Under the open sky it would mirror it and look white.
            Material spilled = Lit("blood_on_ground", new Color(.13f, .007f, .005f), null, .12f);
            spilled.SetFloat("_EnvironmentReflections", 0f);
            spilled.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            spilled.SetFloat("_SpecularHighlights", 0f);
            spilled.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            // Worn on the head: the user's Tripo models, fitted by make_gear.py.
            Lit("oni_mask", Color.white, "oni_mask", .36f, .1f);
            // Worn by villagers, and what stands about: the user's models, brought in by make_worn.py.
            Lit("hunter_vest", Color.white, "hunter_vest", .06f);
            Lit("strawcape", Color.white, "strawcape", .08f);
            Lit("strawhat", Color.white, "strawhat", .12f);
            Lit("firebasket", Color.white, "firebasket", .25f);
            Lit("stolengoods", Color.white, "stolengoods", .25f);
            Material scarf = Lit("face_scarf", Color.white, "face_scarf", .08f);
            scarf.SetFloat("_Cull", (float)CullMode.Off);
            Lit("Body_tabi", new Color(.42f, .46f, .50f), null, .2f);
            Lit("suit_blue", new Color(.16f, .27f, .50f), null, .2f);
            Lit("suit_red", new Color(.52f, .13f, .11f), null, .2f);
            Lit("studio_floor", new Color(.42f, .42f, .41f), null, .1f);
            Lit("studio_line", new Color(.26f, .26f, .26f), null, .1f);
            Garments("Samurai", new Color(.62f, .66f, .72f), Color.white);
            Garments("Wanderer", new Color(2.6f, 1.15f, .62f), new Color(1.9f, 1.6f, 1.25f)); // the same clothes, dyed brown and faded
            Garments("Farmer", new Color(.72f, .56f, .37f), new Color(1.6f, 1.35f, 1.05f), "kimono_plain"); // hemp, gone brown with the earth
            Garments("Weaver", new Color(.50f, .215f, .17f), new Color(1.35f, 1.25f, 1.35f), "kimono_plain"); // madder red over grey
            Garments("Merchant", new Color(.20f, .33f, .21f), new Color(.80f, .72f, .78f), "kimono_plain"); // deep green over nearly black: dye costs money
            Garments("Boy", new Color(.86f, .60f, .20f), new Color(1.15f, 1.35f, 1.9f), "kimono_plain"); // bright yellow over faded blue, seen from afar when he runs
            Garments("Smith", new Color(.33f, .39f, .47f), new Color(.75f, .72f, .70f), "kimono_plain"); // grey-blue under the soot
            Garments("Grandmother", new Color(.47f, .40f, .47f), new Color(1.35f, 1.3f, 1.3f), "kimono_plain"); // faded plum over grey
            Garments("YoungRen", new Color(.52f, .60f, .74f), new Color(1.25f, 1.25f, 1.35f), "kimono_plain"); // a student: undyed grey-blue
            Garments("Shigen", new Color(.80f, .78f, .74f), new Color(.85f, .85f, .92f), "kimono_plain"); // an old teacher in plain white
            Garments("BanditYoung", new Color(.42f, .36f, .27f), new Color(1.05f, .95f, .80f), "kimono_plain"); // hemp that has slept on the ground
            Garments("BanditOld", new Color(.52f, .50f, .46f), new Color(1.5f, 1.2f, .9f), "kimono_plain"); // grey gone brown
            Garments("BanditBoss", new Color(.17f, .13f, .13f), new Color(.62f, .52f, .52f), "kimono_plain"); // nearly black, taken from somebody richer
            Garments("GuardOld", new Color(.36f, .40f, .36f), new Color(.95f, .90f, .80f), "kimono_plain"); // grey-green, washed many times
            Garments("GuardYoung", new Color(.46f, .24f, .17f), new Color(.85f, .80f, .78f), "kimono_plain"); // rust red, to be seen
            Garments("CampCook", new Color(.50f, .41f, .28f), new Color(1.0f, .86f, .70f), "kimono_plain"); // ochre under grease and smoke
            Garments("CampGuard", new Color(.25f, .30f, .36f), new Color(1.25f, 1.05f, .85f), "kimono_plain"); // faded blue over brown
            Garments("CampArcher", new Color(.27f, .33f, .22f), new Color(.80f, .78f, .66f), "kimono_plain"); // moss green: he does not want to be seen
            Garments("Daikichi", new Color(.60f, .62f, .60f), new Color(.92f, .86f, .76f), "kimono_plain"); // cheap blue, washed out by the rain
            Garments("Headman", new Color(.30f, .27f, .34f), new Color(1.0f, .95f, .90f), "kimono_plain"); // dark plum, the one good kimono of the village
            Garments("WellWoman", new Color(.20f, .29f, .42f), new Color(1.15f, 1.10f, 1.05f), "kimono_plain"); // indigo, dyed at home
            Garments("Sawyer", new Color(.55f, .47f, .33f), new Color(1.1f, .95f, .75f), "kimono_plain"); // the colour of sawdust
            Garments("BlindWoman", new Color(.62f, .59f, .52f), new Color(1.3f, 1.25f, 1.15f), "kimono_plain"); // undyed: she does not see it
            Garments("Girl", new Color(.74f, .36f, .22f), new Color(1.35f, 1.1f, .95f), "kimono_plain"); // persimmon, to be found among the trees
            Garments("OldRider", new Color(.24f, .28f, .24f), new Color(.75f, .66f, .56f), "kimono_plain"); // the dark green of Raizo's riders, gone pale
            Garments("Hunter", new Color(.30f, .33f, .24f), new Color(.80f, .72f, .60f), "kimono_plain"); // moss and bark
            // The fort: who stands watch wears the dark green of Raizo's riders, who lives there wears what he has.
            Garments("FortSergeant", new Color(.30f, .42f, .32f), new Color(.60f, .54f, .48f), "kimono_plain");
            Garments("FortLong", new Color(.38f, .50f, .36f), new Color(.72f, .64f, .54f), "kimono_plain");
            Garments("FortHeavy", new Color(.34f, .44f, .30f), new Color(.66f, .58f, .50f), "kimono_plain");
            Garments("FortSword", new Color(.32f, .46f, .38f), new Color(.58f, .52f, .50f), "kimono_plain");
            Garments("FortArcher", new Color(.44f, .54f, .34f), new Color(.80f, .72f, .58f), "kimono_plain");
            Garments("FortRounder", new Color(.40f, .48f, .40f), new Color(.78f, .68f, .56f), "kimono_plain");
            Garments("FortKeeper", new Color(.59f, .23f, .18f), new Color(.95f, .88f, .82f), "kimono_plain"); // brick red, the sleeves tied back long ago
            Garments("FortGroom", new Color(.59f, .47f, .33f), new Color(1.15f, .98f, .78f), "kimono_plain"); // straw and horse
            Garments("FortGambler", new Color(.36f, .45f, .68f), new Color(1.0f, .95f, 1.05f), "kimono_plain"); // a good blue, won and not yet lost again
            Garments("FortWinner", new Color(.46f, .42f, .47f), new Color(.70f, .66f, .66f), "kimono_plain"); // grey, without a stain
            Garments("FortDrinker", new Color(.62f, .50f, .38f), new Color(1.05f, .85f, .68f), "kimono_plain"); // it was brown before the sake, too
            Garments("Burner", new Color(.27f, .26f, .25f), new Color(.95f, .85f, .75f), "kimono_plain"); // whatever colour it was, the smoke has taken it
            Lit("Wanderer_hat", new Color(.72f, .60f, .38f), "thatch", .1f).SetFloat("_Cull", (float)CullMode.Off);
            // Characters imported whole (Tools/AssetPipeline/import_character.py) carry one textured material.
            foreach (string path in Directory.GetFiles(Paths.Textures, "*_body.png"))
            {
                Material whole = Lit(Path.GetFileNameWithoutExtension(path), Color.white, Path.GetFileNameWithoutExtension(path));
                whole.SetFloat("_Cull", (float)CullMode.Off);
            }

            foreach (string path in Directory.GetFiles(Paths.Textures, "*_?.png"))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                if (name.EndsWith("_n")) continue;
                if (IsLeaf(name)) Leaf(name, TintFor(name), name, .10f, 5f);
                else Lit(name, new Color(.55f, .50f, .46f), name, .1f);
            }
            // Houses made by Tools/AssetPipeline/make_house.py.
            foreach (string name in new[] { "clay", "tatami", "scroll", "paintings" }) Built(name, name, Color.white);
            Built("timber", "timber", new Color(1.65f, 1.7f, 1.75f));
            Built("boards", "boards", new Color(1.5f, 1.55f, 1.6f));
            Built("thatch_cut", "thatch_cut", new Color(1.4f, 1.4f, 1.4f));
            Built("thatch_slope", "thatch_slope", new Color(1.35f, 1.4f, 1.5f)).SetFloat("_Cull", (float)CullMode.Off);
            Built("washi", "washi", Color.white).SetColor("_EmissionColor", new Color(.17f, .145f, .10f)); // daylight comes through paper
            Built("lamp_paper", "washi", Color.white).SetColor("_EmissionColor", new Color(1.5f, .82f, .36f));
            Built("ember", null, new Color(.3f, .05f, .01f)).SetColor("_EmissionColor", new Color(3.2f, .75f, .12f));
            Built("footing", "rock", Color.white);
            Built("earth_floor", "dirt", new Color(1.5f, 1.5f, 1.5f));
            Built("log", "bark_maple", Color.white);
            Built("old_bamboo", "bamboo", new Color(1.15f, .80f, .75f));
            Built("noren", "fabric", new Color(.17f, .26f, .44f));
            Built("glaze", null, new Color(.24f, .15f, .085f), .6f);
            Built("cast_iron", null, new Color(.075f, .07f, .068f), .4f);
            Built("ash", null, new Color(.36f, .35f, .33f));
            Built("charcoal", null, new Color(.025f, .023f, .022f));
            Built("water", null, new Color(.03f, .045f, .045f), .9f);
            Lit("under_ground", new Color(.055f, .048f, .035f), null, 0f).SetFloat("_Cull", (float)CullMode.Off);
            Get("stream", "Game/Stream").SetTexture("_BumpMap", Paths.Load<Texture2D>(Paths.Textures + "/ripples_n.png"));
            // The village (make_village.py).
            Built("shingles", "shingles", new Color(1.35f, 1.4f, 1.5f));
            Built("roof_tiles", "roof_tiles", new Color(1.35f, 1.4f, 1.45f));
            Built("tile_edge", null, new Color(.17f, .185f, .20f), .35f);
            Built("lime", "plaster", new Color(1.05f, 1.05f, 1.05f));
            Material wall = Built("castle_stone", "castle_stone", new Color(1.3f, 1.32f, 1.35f));
            wall.SetFloat("_Relief", 1f);
            wall.EnableKeyword("_RELIEF"); // the height of every stone lies in the alpha of its picture
            Built("charred", "timber", new Color(.20f, .19f, .19f)); // what the fire left of the fort
            Built("banner", "fabric", new Color(.62f, .13f, .07f)).SetFloat("_Cull", (float)CullMode.Off);
            Built("dark_boards", "boards", new Color(.95f, .95f, 1f));
            Built("straw", "thatch_slope", new Color(1.95f, 1.75f, 1.35f));
            Built("kiln_clay", "clay", new Color(.50f, .44f, .40f)); // baked and black with smoke
            Built("fur", "fabric", new Color(.30f, .19f, .11f)).SetFloat("_Cull", (float)CullMode.Off);
            Built("raw_hide", "washi", new Color(.74f, .62f, .47f)).SetFloat("_Cull", (float)CullMode.Off);
            Built("rope", null, new Color(.42f, .33f, .19f));
            Built("copper", null, new Color(.50f, .25f, .13f));
            Built("comb_wood", null, new Color(.66f, .47f, .25f)); // boxwood, worn by hands
            Built("lacquer_box", "lacquer_box", Color.white);
            Built("box_black", null, new Color(.035f, .020f, .017f), .5f);
            Built("old_brass", null, new Color(.52f, .36f, .15f), .55f);
            Built("old_gold", null, new Color(.85f, .58f, .16f), .6f);
            Built("keep_cloth", "fabric", new Color(.60f, .57f, .50f)); // white once
            Built("sack", "washi", new Color(.60f, .50f, .36f));
            // Ren's bag (make_bag.py), from the user's Tripo model.
            Lit("bundle", new Color(1.5f, 1.5f, 1.5f), "bundle", .16f).SetFloat("_Cull", (float)CullMode.Off);
            Lit("bag_strap", new Color(.10f, .14f, .26f), "fabric", .1f).SetFloat("_Cull", (float)CullMode.Off);
            Lit("bundle_cloth", new Color(1.5f, 1.5f, 1.5f), "bundle_cloth", .12f);
            Lit("bag_mat", new Color(.74f, .71f, .62f), "tatami", .08f).SetFloat("_Cull", (float)CullMode.Off);
            Lit("bear_fur", Color.white, "bear_fur", .12f); // make_pelt.py
            Lit("bear_hide", Color.white, "bear_hide", .16f);
            Lit("wolf_fur", Color.white, "wolf_fur", .12f); // from here on make_goods.py
            Lit("fang", Color.white, "fang", .55f);
            Lit("hunter_knife", Color.white, "hunter_knife", .42f, .25f);
            Lit("old_knife", Color.white, "old_knife", .18f);
            Lit("meat", Color.white, "meat", .22f);
            Lit("map_folded", Color.white, "map_folded", .06f);
            Built("red_cloth", "fabric", new Color(.42f, .10f, .07f));
            Built("canvas", null, new Color(.40f, .36f, .28f)).SetFloat("_Cull", (float)CullMode.Off); // cloth of a trader, seen from both sides
            Built("track", "dirt", new Color(.50f, .47f, .45f));
            Built("print", "dirt", new Color(.27f, .24f, .22f));
            Lit("night_cloth", new Color(.105f, .105f, .125f), "fabric", .08f).SetFloat("_Cull", (float)CullMode.Off);
            Lit("night_wrap", new Color(.075f, .075f, .090f), "fabric", .08f).SetFloat("_Cull", (float)CullMode.Off);
            Material snow = Lit("snow_ground", new Color(.80f, .85f, .95f), null, .12f);
            snow.SetTexture("_BumpMap", Paths.Load<Texture2D>(Paths.Textures + "/dirt_n.png"));
            snow.SetFloat("_BumpScale", .55f);
            snow.EnableKeyword("_NORMALMAP");
            Lit("horse", Color.white, "horse", .32f);
            Lit("horse_eye", new Color(.012f, .009f, .008f), null, .92f);
            Lit("horse_hoof", new Color(.085f, .07f, .055f), null, .25f);
            Lit("horse_cloth", new Color(.10f, .15f, .27f), "fabric", .08f).SetFloat("_Cull", (float)CullMode.Off);
            Lit("horse_rope", new Color(.40f, .31f, .18f), null, .1f);
            Lit("horse_hair", new Color(.020f, .017f, .016f), null, .04f).SetFloat("_Cull", (float)CullMode.Off);
            Built("leaf_green", null, new Color(.17f, .29f, .09f), .25f).SetFloat("_Cull", (float)CullMode.Off);
            Built("mugwort", null, new Color(.52f, .62f, .44f), .1f).SetFloat("_Cull", (float)CullMode.Off);
            Built("mugwort_tip", null, new Color(.86f, .74f, .46f), .1f);
            Built("persimmon", null, new Color(.80f, .30f, .06f), .45f);
            Built("mushroom", null, new Color(.46f, .31f, .20f), .25f);
            Built("fresh_boards", "boards", new Color(2.7f, 2.5f, 2.15f));
            Built("radish", null, new Color(.80f, .78f, .70f), .3f);
            Built("plain_steel", null, new Color(.42f, .43f, .45f), .7f);

            Leaf("spray_pine", new Color(.92f, 1f, .98f), "spray_pine", .10f, 9f).SetFloat("_Cutoff", .5f); // from afar the needles must not melt into leaves
            Leaf("spray_maple", Color.white, "spray_maple", .10f, 6f);
            Leaf("spray_cedar", new Color(1.05f, 1.08f, .95f), "spray_cedar", .10f, 22f).SetFloat("_Cutoff", .42f);
            Leaf("spray_fern", new Color(1f, 1.05f, .85f), "spray_fern", .04f, .8f);
            Leaf("bamboo_leaf", new Color(.42f, .55f, .16f), null, .22f, 9f);
            Material grass = Leaf("grass_blade", new Color(.38f, .50f, .17f), null, .05f, .4f);
            grass.SetColor("_RootColor", new Color(.10f, .14f, .04f));
            grass.SetFloat("_UpNormal", 1f);
            grass.SetFloat("_Translucency", .3f);

            Particle("sparks", new Color(4f, 2.1f, .7f, 1f), true);
            Particle("blade_trail", new Color(1.25f, 1.25f, 1.25f, 1f), true);
            Material("blade_trail").SetFloat("_Cull", (float)CullMode.Off);
            Particle("blood", new Color(.30f, .01f, .01f, .9f), false);
            Particle("straw_bits", new Color(.80f, .64f, .34f, .95f), false);
            Particle("smoke", new Color(1f, 1f, 1f, 1f), false);
            Particle("snow", new Color(.86f, .90f, 1f, .85f), false);
            Interface();
            Particle("falling_leaf", new Color(.75f, .22f, .06f, 1f), false);
            AssetDatabase.SaveAssets();
        }

        /// <summary>What is drawn on the screen, not in the world.</summary>
        private static void Interface()
        {
            Material life = Get("life", "Game/UI/LifeSword");
            life.SetTexture("_MainTex", Paths.Load<Texture2D>(Paths.Textures + "/life.png"));
            life.SetTexture("_Dark", Paths.Load<Texture2D>(Paths.Textures + "/life_dark.png"));
            life.SetTexture("_Map", Paths.Load<Texture2D>(Paths.Textures + "/life_map.png"));
            life.SetTexture("_Shards", Paths.Load<Texture2D>(Paths.Textures + "/shards_map.png"));
            Get("chart", "Game/UI/Chart");
            Get("scroll_sheet", "Game/UI/Scroll").SetTexture("_Paper", Paths.Load<Texture2D>(Paths.Textures + "/chart_paper.png"));
        }

        private static bool OnScreen(string name) => name == "mark" || name == "aim" || name == "book" || name.StartsWith("found_") || name.StartsWith("skill_") || name == "life" || name == "life_dark" || name.StartsWith("chart");

        private static bool IsLeaf(string name) => name.StartsWith("spray_") || name.Length > 2 && name[name.Length - 2] == '_' && "1256".IndexOf(name[name.Length - 1]) >= 0;

        private static Color TintFor(string name) => name.StartsWith("Maple") ? new Color(1.25f, .42f, .20f) : name.StartsWith("Pine") ? new Color(.55f, .72f, .52f) : Color.white;

        /// <summary>The kimono and hakama of ArtSource/Clothes. Everyone wears the same pictures in a colour of his own.</summary>
        private static void Garments(string who, Color kimono, Color hakama, string cloth = "kimono")
        {
            foreach ((string part, string picture, Color color) in new[] { ("kimono", cloth, kimono), ("hakama", "hakama", hakama), ("trim", "fabric", new Color(.06f, .07f, .11f)) })
            {
                Material m = Lit($"{who}_{part}", color, picture);
                m.SetFloat("_Cull", (float)CullMode.Off);
                m.doubleSidedGI = true;
                if (part != "kimono") continue;
                m.SetTexture("_BumpMap", Paths.Load<Texture2D>($"{Paths.Textures}/kimono_n.png")); // the same folds, whatever the dye
                m.EnableKeyword("_NORMALMAP");
            }
            Lit(who + "_tabi", new Color(.78f, .76f, .71f), null, .12f);
        }

        /// <summary>Hair and brows: cards cut out by the picture's alpha.</summary>
        private static void Strands(string name, float smoothness, float cutoff)
        {
            Material m = Lit(name, Color.white, name, smoothness);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", cutoff);
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.renderQueue = (int)RenderQueue.AlphaTest;
        }

        internal static Material Lit(string name, Color color, string texture, float smoothness = -1f, float metallic = 0f)
        {
            Material m = Get(name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness < 0f ? 1f : smoothness);
            if (texture == null) return m;
            m.SetTexture("_BaseMap", Paths.Load<Texture2D>($"{Paths.Textures}/{texture}.png"));
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Paths.Textures}/{texture}_n.png");
            if (normal != null) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
            if (smoothness < 0f) { m.SetFloat("_SmoothnessTextureChannel", 1f); m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"); }
            return m;
        }

        private static void Glow(string name, Color color, float strength)
        {
            Material m = Lit(name, color, null, .1f);
            m.SetColor("_EmissionColor", color * strength);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        /// <summary>A material of Game/Built. Without a picture it is one colour, as smooth as told.</summary>
        private static Material Built(string name, string texture, Color tint, float smoothness = .1f)
        {
            Material m = Get(name, "Game/Built");
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", texture == null ? smoothness : 1f);
            if (texture == null) return m;
            m.SetTexture("_BaseMap", Paths.Load<Texture2D>($"{Paths.Textures}/{texture}.png"));
            m.SetTexture("_BumpMap", Paths.Load<Texture2D>($"{Paths.Textures}/{texture}_n.png"));
            return m;
        }

        private static Material Leaf(string name, Color tint, string texture, float wind, float bendHeight)
        {
            Material m = Get(name, "Game/Foliage");
            m.SetColor("_BaseColor", tint);
            m.SetColor("_RootColor", tint * .8f);
            m.SetFloat("_Wind", wind);
            m.SetFloat("_BendHeight", bendHeight);
            if (texture != null) m.SetTexture("_BaseMap", Paths.Load<Texture2D>($"{Paths.Textures}/{texture}.png"));
            return m;
        }

        private static void Particle(string name, Color color, bool additive)
        {
            Material m = Get(name, "Universal Render Pipeline/Particles/Unlit");
            m.SetColor("_BaseColor", color);
            m.SetTexture("_BaseMap", Paths.Load<Texture2D>($"{Paths.Textures}/soft_dot.png"));
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        private static Material Get(string name, string shader)
        {
            string path = $"{Paths.Materials}/{name}.mat";
            Shader found = Shader.Find(shader) ?? throw new FileNotFoundException("Shader " + shader);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(found); AssetDatabase.CreateAsset(m, path); }
            m.shader = found;
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static IEnumerable<HumanBone> Joints()
        {
            HumanBone Joint(string human, string bone) => new HumanBone { humanName = human, boneName = "mixamorig:" + bone, limit = new HumanLimit { useDefaultValues = true } };
            foreach ((string human, string bone) in new[] { ("Hips", "Hips"), ("Spine", "Spine"), ("Chest", "Spine1"), ("UpperChest", "Spine2"), ("Neck", "Neck"), ("Head", "Head") }) yield return Joint(human, bone);
            foreach (string side in new[] { "Left", "Right" })
            {
                foreach ((string human, string bone) in new[] { ("Shoulder", "Shoulder"), ("UpperArm", "Arm"), ("LowerArm", "ForeArm"), ("Hand", "Hand"), ("UpperLeg", "UpLeg"), ("LowerLeg", "Leg"), ("Foot", "Foot"), ("Toes", "ToeBase") })
                    yield return Joint(side + human, side + bone);
                foreach (string finger in new[] { "Thumb", "Index", "Middle", "Ring", "Little" })
                {
                    string[] parts = { "Proximal", "Intermediate", "Distal" };
                    for (int i = 0; i < parts.Length; i++) yield return Joint($"{side} {finger} {parts[i]}", $"{side}Hand{(finger == "Little" ? "Pinky" : finger)}{i + 1}");
                }
            }
        }

        private static void ImportModels()
        {
            Dictionary<string, Material> materials = Directory.GetFiles(Paths.Materials, "*.mat")
                .ToDictionary(p => Path.GetFileNameWithoutExtension(p), p => Paths.Load<Material>(p.Replace('\\', '/')));

            foreach (string path in Directory.GetFiles(Paths.Models, "*.fbx").Select(p => p.Replace('\\', '/')))
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                bool person = People.Contains(Path.GetFileNameWithoutExtension(path));
                importer.animationType = person ? ModelImporterAnimationType.Human : HorseSetup.IsModel(path) || BeastSetup.IsModel(path) ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None; // None leaves the skin without its bones
                if (person)
                {
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    // Every model has the joints of Body under the same names. Told outright: Unity's own guess loses its way among the bones of the clothes.
                    HumanDescription bones = importer.humanDescription;
                    bones.human = Joints().ToArray();
                    bones.skeleton = Paths.Load<GameObject>(path).GetComponentsInChildren<Transform>(true)
                        .Select(t => new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale }).ToArray();
                    importer.humanDescription = bones;
                }
                importer.importAnimation = false;
                importer.importCameras = importer.importLights = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.importNormals = ModelImporterNormals.Import;
                importer.isReadable = false;
                foreach (Material slot in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().ToArray())
                    if (materials.TryGetValue(slot.name, out Material m)) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), slot.name), m);
                    else Debug.LogWarning($"{path}: no material for slot '{slot.name}'");
                importer.SaveAndReimport();
            }

            foreach (string path in Directory.GetFiles(Paths.Animations, "*.fbx").Select(p => p.Replace('\\', '/')))
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.SaveAndReimport();
                bool death = path.Contains("Death");
                ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
                foreach (ModelImporterClipAnimation clip in clips)
                {
                    clip.name = Path.GetFileNameWithoutExtension(path);
                    clip.loopTime = clip.loopPose = !death;
                    clip.lockRootRotation = clip.lockRootHeightY = true;
                    clip.keepOriginalOrientation = false;
                    // Recorded turned sideways to a rifle; this makes the steps go straight ahead (see the Steps test).
                    clip.rotationOffset = path.Contains("Run_") ? RunOffset : path.Contains("Walk_Aiming") ? DuelWalkOffset : 0f;
                    clip.keepOriginalPositionY = true;
                    clip.lockRootPositionXZ = death;
                }
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }
        }
    }
}
