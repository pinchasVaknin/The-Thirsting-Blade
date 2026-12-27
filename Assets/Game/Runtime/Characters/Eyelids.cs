using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>Opens and shuts the eyes of a person. The models have no lids that move: shut, the ball of the eye wears a picture of the lid (make_eyelid_textures.py).</summary>
    public sealed class Eyelids
    {
        private readonly Renderer _eyes;
        private readonly int _slot;
        private readonly MaterialPropertyBlock _closed;
        private readonly Blinking _blinking;
        private bool _shut;

        public Eyelids(Renderer[] skins, Texture2D lid, int seed)
        {
            _blinking = new Blinking(seed);
            foreach (Renderer part in skins)
            {
                Material[] materials = part.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (lid != null && materials[i] != null && materials[i].name.EndsWith("_eye")) { _eyes = part; _slot = i; }
                }
            }
            _closed = new MaterialPropertyBlock();
            if (lid != null) _closed.SetTexture("_BaseMap", lid);
            _closed.SetFloat("_Smoothness", .3f);
        }

        public void Tick(float dt, bool asleep)
        {
            _blinking.Tick(dt);
            Set(asleep || _blinking.Shut);
        }

        public void Set(bool shut)
        {
            if (_eyes == null || _shut == shut) return;
            _shut = shut;
            _eyes.SetPropertyBlock(shut ? _closed : null, _slot);
        }
    }
}
