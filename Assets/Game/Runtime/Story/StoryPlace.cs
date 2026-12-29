using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>A place or a thing in the world that the story knows by name. Things are its children and can be shown and hidden.</summary>
    public sealed class StoryPlace : MonoBehaviour
    {
        [SerializeField] private string called = "";
        [SerializeField, Tooltip("How near is there, metres.")] private float reach = 4f;
        [SerializeField, Tooltip("The things begin hidden.")] private bool hidden;

        /// <summary>So many bushes of mugwort stand at the edge of the trees, "Mugwort0" and on; Ume wants fewer.</summary>
        public const int Plants = 8;

        private static readonly Dictionary<string, StoryPlace> All = new Dictionary<string, StoryPlace>();

        public string Called => called;
        /// <summary>How near is there, metres.</summary>
        public float Reach => reach;

        public static StoryPlace Find(string name) => All.TryGetValue(name, out StoryPlace place) ? place : throw new KeyNotFoundException($"The story knows no place '{name}'");

        /// <summary>Null as long as its land is not loaded.</summary>
        public static StoryPlace IfThere(string name) => All.TryGetValue(name, out StoryPlace place) ? place : null;

        private void Awake() => Show(!hidden);
        private void OnEnable() => All[called] = this;
        private void OnDisable() => All.Remove(called);

        public bool Shown { get; private set; }

        public void Show(bool shown)
        {
            Shown = shown;
            foreach (Transform thing in transform) thing.gameObject.SetActive(shown);
        }

        /// <summary>It is no longer there to be had, though it is still seen for a moment.</summary>
        public void Taken() => Shown = false;

        public float DistanceTo(Vector3 point)
        {
            Vector3 to = point - transform.position;
            to.y = 0f;
            return to.magnitude;
        }

        public bool Holds(Vector3 point) => DistanceTo(point) < reach;
    }
}
