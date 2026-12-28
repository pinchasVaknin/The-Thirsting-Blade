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

        private static readonly Dictionary<string, StoryPlace> All = new Dictionary<string, StoryPlace>();

        public string Called => called;

        public static StoryPlace Find(string name) => All.TryGetValue(name, out StoryPlace place) ? place : throw new KeyNotFoundException($"The story knows no place '{name}'");

        private void Awake() => Show(!hidden);
        private void OnEnable() => All[called] = this;
        private void OnDisable() => All.Remove(called);

        public bool Shown { get; private set; }

        public void Show(bool shown)
        {
            Shown = shown;
            foreach (Transform thing in transform) thing.gameObject.SetActive(shown);
        }

        public float DistanceTo(Vector3 point)
        {
            Vector3 to = point - transform.position;
            to.y = 0f;
            return to.magnitude;
        }

        public bool Holds(Vector3 point) => DistanceTo(point) < reach;
    }
}
