using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>A place where the player can sit down. It stands where the feet go, and looks the way the player will.</summary>
    public sealed class Seat : MonoBehaviour
    {
        private const float Reach = 1.35f;

        [SerializeField] private SeatKind kind;
        [SerializeField, Tooltip("How thick a cushion lies there, metres.")] private float softness;

        [SerializeField, Tooltip("Somebody else may sit here too: then Ren sits so far aside, as the seat looks. Zero: it is his alone.")] private float aside;
        private Vector3 _middle;

        private void Awake() => _middle = transform.position;

        /// <summary>In the middle when it is free, beside the other one when somebody sits there.</summary>
        private void MakesRoom()
        {
            if (aside == 0f) return;
            bool taken = false;
            foreach (VillagerMind who in VillagerMind.All) taken |= who.isActiveAndEnabled && (who.transform.position - _middle).sqrMagnitude < 1f;
            transform.position = taken ? _middle + transform.right * aside : _middle;
        }

        private static readonly List<Seat> All = new List<Seat>();

        public SeatKind Kind => kind;
        public float Softness => softness;

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        /// <summary>The nearest one within reach, or null.</summary>
        public static Seat Near(Vector3 place, out float distance)
        {
            Seat best = null;
            distance = Reach;
            foreach (Seat seat in All)
            {
                seat.MakesRoom();
                Vector3 to = seat.transform.position - place;
                if (Mathf.Abs(to.y) > .7f) continue;
                to.y = 0f;
                if (to.magnitude >= distance) continue;
                distance = to.magnitude;
                best = seat;
            }
            return best;
        }
    }
}
