using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>A thing that lies somewhere in the world until Ren takes it, once: E, and it goes into his bag. A new one: this on the thing, with what it is; its words in <see cref="LyingGoods"/>.</summary>
    public sealed class LyingGood : MonoBehaviour
    {
        [SerializeField] private Goods what;

        public static readonly List<LyingGood> All = new List<LyingGood>();
        public Goods What => what;
        /// <summary>By this it is remembered that it is gone.</summary>
        public string Place => "lay_" + what;

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);
    }
}
