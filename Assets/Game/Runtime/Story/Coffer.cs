using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>A chest or box that Ren can open, wherever it stands: its lid, and the thing in it. What it holds says the <see cref="Hoard"/> of the same name. It looks to where he kneels.</summary>
    public sealed class Coffer : MonoBehaviour
    {
        private const float Wide = 105f;

        [SerializeField, Tooltip("The Hoard that lies in it.")] private string place = "";
        [SerializeField] private Transform hinge;
        [SerializeField, Tooltip("What is seen in it.")] private GameObject inside;
        [SerializeField] private AudioClip creak;
        [SerializeField, Tooltip("Metres: half its width, and from the hinge to the edge that is lifted.")] private float half = .30f, lid = .38f;

        private static readonly List<Coffer> Loaded = new List<Coffer>();

        /// <summary>All that are in the world now.</summary>
        public static IReadOnlyList<Coffer> All => Loaded;
        public static Coffer In(string place) { foreach (Coffer one in Loaded) if (one.place == place) return one; return null; }

        public Hoard Holds { get; private set; }
        public bool Emptied { get; private set; }
        public Transform Inside => inside == null ? null : inside.transform;
        /// <summary>From its middle to the side he kneels at, and how far apart his hands take the lid.</summary>
        public float Front => lid * .5f;
        public float Half => half;
        /// <summary>The middle of the edge he lifts, as the lid stands now.</summary>
        public Vector3 Edge => hinge.TransformPoint(0f, 0f, lid);

        private void Awake() => Holds = Hoard.Of(place);
        private void OnEnable() => Loaded.Add(this);
        private void OnDisable() => Loaded.Remove(this);

        public void Creaks() => AudioSource.PlayClipAtPoint(creak, transform.position, .5f);
        /// <param name="open">0 shut, 1 it stands open.</param>
        public void Turn(float open) => hinge.localRotation = Quaternion.Euler(-Wide * open, 0f, 0f);

        /// <summary>He has been here, now or on another day.</summary>
        public void IsEmpty()
        {
            Emptied = true;
            Turn(1f);
            if (inside != null) Destroy(inside);
            inside = null;
        }
    }
}
