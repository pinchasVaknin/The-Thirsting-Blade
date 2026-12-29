using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    internal static class Paths
    {
        public const string Root = "Assets/Game";
        public const string Models = Root + "/Art/Models";
        public const string Textures = Root + "/Art/Textures";
        public const string Audio = Root + "/Art/Audio";
        public const string Animations = Root + "/Art/Animations";
        public const string Materials = Root + "/Art/Materials";
        public const string Prefabs = Root + "/Prefabs";
        public const string Data = Root + "/Data";
        public const string Scenes = Root + "/Scenes";
        public const string Settings = Root + "/Settings";

        public static void EnsureFolders()
        {
            foreach (string folder in new[] { Materials, Prefabs, Data, Scenes, Settings }) Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
        }

        public static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new FileNotFoundException($"Missing {typeof(T).Name}: {path}");
            return asset;
        }

        /// <summary>Creates the asset, or overwrites its contents while keeping its identity so references survive.</summary>
        public static T Save<T>(T asset, string path) where T : Object
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null) { AssetDatabase.CreateAsset(asset, path); return asset; }
            string name = existing.name;
            EditorUtility.CopySerialized(asset, existing);
            existing.name = name;
            EditorUtility.SetDirty(existing);
            return existing;
        }

        /// <summary>Fills private serialized fields, the same way the Inspector does.</summary>
        public static void Wire(Object target, params (string field, object value)[] values)
        {
            var serialized = new SerializedObject(target);
            foreach ((string field, object value) in values)
            {
                SerializedProperty property = serialized.FindProperty(field) ?? throw new System.ArgumentException($"{target.GetType().Name} has no field '{field}'");
                if (value is Object single && single == null || value is Object[] many && System.Array.Exists(many, o => o == null))
                    throw new System.ArgumentException($"{target.GetType().Name}.{field} would be saved empty");
                switch (value)
                {
                    case Object reference: property.objectReferenceValue = reference; break;
                    case Object[] list:
                        property.arraySize = list.Length;
                        for (int i = 0; i < list.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
                        break;
                    case bool yes: property.boolValue = yes; break;
                    case float number: property.floatValue = number; break;
                    case int whole: property.intValue = whole; break;
                    case string text: property.stringValue = text; break;
                    case System.Enum choice: property.enumValueIndex = System.Convert.ToInt32(choice); break;
                    case int[] numbers:
                        property.arraySize = numbers.Length;
                        for (int i = 0; i < numbers.Length; i++) property.GetArrayElementAtIndex(i).intValue = numbers[i];
                        break;
                    case string[] texts:
                        property.arraySize = texts.Length;
                        for (int i = 0; i < texts.Length; i++) property.GetArrayElementAtIndex(i).stringValue = texts[i];
                        break;
                    default: throw new System.ArgumentException($"Cannot wire {field}");
                }
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
