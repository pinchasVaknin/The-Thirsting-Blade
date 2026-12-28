using UnityEngine;

namespace Game
{
    /// <summary>
    /// Keeps a body as it is while the game is paused. The Animator writes its own standing pose every frame, even when no time passes, and what this game poses over it
    /// comes only with time: so in a pause everybody stood up. Switched off, the Animator leaves the bones where they are.
    /// </summary>
    public struct Stillness
    {
        private bool _still, _was;

        /// <summary>Asked before posing. True: leave the body alone in this frame.</summary>
        public bool Holds(Animator animator)
        {
            if (!_still) return false;
            if (GameTime.Paused) return true;
            _still = false;
            animator.enabled = _was; // it writes again from the next frame on; until then the body stays
            return true;
        }

        /// <summary>Told after posing: in the frame in which the pause began the pose is still right.</summary>
        public void Posed(Animator animator)
        {
            if (!GameTime.Paused || _still) return;
            _still = true;
            _was = animator.enabled;
            animator.enabled = false;
        }
    }
}
