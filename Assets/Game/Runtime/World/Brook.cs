using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game
{
    /// <summary>
    /// Running water mirrors what stands over it (Stream.shader, _StreamMirror): a second, small picture from below the surface, taken only while water near the player is in sight.
    /// It is heard from where it is nearest.
    /// </summary>
    [DefaultExecutionOrder(300)] // after the camera
    public sealed class Brook : MonoBehaviour
    {
        /// <summary>Nearer than the first it mirrors fully, further than the second not at all: there only the sky is seen in it.</summary>
        private const float Full = 17f, Ends = 27f;
        private const float Sees = 42f;
        private const int High = 288;
        private static readonly int Picture = Shader.PropertyToID("_StreamMirror"), Much = Shader.PropertyToID("_StreamMirrors");

        [SerializeField] private Vector3[] runs;
        [SerializeField] private AudioSource voice;

        private Camera _below;
        private RenderTexture _picture;

        /// <summary>For measuring what it costs.</summary>
        public static bool Off { get; set; } = Array.IndexOf(Environment.GetCommandLineArgs(), "-nomirror") >= 0;
        public bool Mirrors => _below != null && _below.enabled;
        /// <summary>The middle of the water, every few metres.</summary>
        public Vector3[] Runs => runs;

        public void Lies(Vector3[] middle, AudioSource sound) => (runs, voice) = (middle, sound);

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += Begins;
            RenderPipelineManager.endCameraRendering += Over;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Begins;
            RenderPipelineManager.endCameraRendering -= Over;
            Shader.SetGlobalFloat(Much, 0f);
            if (_below != null) Destroy(_below.gameObject);
            if (_picture != null) { _picture.Release(); Destroy(_picture); }
            (_below, _picture) = (null, null);
        }

        // Seen in a mirror every surface is turned the other way round.
        private void Begins(ScriptableRenderContext context, Camera camera) { if (camera == _below) GL.invertCulling = true; }
        private void Over(ScriptableRenderContext context, Camera camera) { if (camera == _below) GL.invertCulling = false; }

        private void LateUpdate()
        {
            Camera view = Camera.main;
            if (view == null) return;
            Vector3 eye = view.transform.position, near = default;
            float nearest = float.MaxValue, seen = float.MaxValue, height = 0f, sum = 0f;
            for (int i = 0; i < runs.Length; i++)
            {
                float far = (runs[i] - eye).sqrMagnitude;
                if (far < nearest) (nearest, near) = (far, runs[i]);
                if (far > Ends * Ends * 2f) continue;
                Vector3 at = view.WorldToViewportPoint(runs[i]);
                if (at.z < -4f || at.z > 4f && (at.x < -.25f || at.x > 1.25f)) continue;
                seen = Mathf.Min(seen, far);
                float counts = 1f / (4f + far);
                (height, sum) = (height + runs[i].y * counts, sum + counts);
            }
            voice.transform.position = near;
            float much = Off || sum <= 0f ? 0f : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Full, Ends, Mathf.Sqrt(seen)));
            height /= Mathf.Max(sum, 1e-6f);
            if (eye.y < height + .05f) much = 0f;
            Shader.SetGlobalFloat(Much, much);
            if (much <= 0f) { if (_below != null) _below.enabled = false; return; }
            if (_below == null) Make();
            _below.enabled = true;
            // The same picture, mirrored in the surface: what is seen at a point of the water stands at the same point of this one.
            Matrix4x4 mirror = Matrix4x4.identity;
            (mirror.m11, mirror.m13) = (-1f, 2f * height);
            Vector3 ahead = view.transform.forward;
            _below.transform.SetPositionAndRotation(new Vector3(eye.x, 2f * height - eye.y, eye.z), Quaternion.LookRotation(new Vector3(ahead.x, -ahead.y, ahead.z)));
            (_below.fieldOfView, _below.aspect) = (view.fieldOfView, view.aspect);
            _below.ResetProjectionMatrix();
            _below.worldToCameraMatrix = view.worldToCameraMatrix * mirror;
        }

        private void Make()
        {
            _picture = new RenderTexture(High * 16 / 9, High, 16, RenderTextureFormat.DefaultHDR) { name = "Mirror of the stream", wrapMode = TextureWrapMode.Clamp };
            _below = new GameObject("Mirror of the stream").AddComponent<Camera>();
            _below.transform.SetParent(transform, false);
            (_below.targetTexture, _below.depth, _below.nearClipPlane, _below.farClipPlane) = (_picture, -10f, .1f, Sees);
            _below.cullingMask = ~((1 << 4) | (1 << 5)); // not the water itself, nothing of the interface
            (_below.allowMSAA, _below.useOcclusionCulling) = (false, false);
            UniversalAdditionalCameraData with = _below.GetUniversalAdditionalCameraData();
            (with.renderShadows, with.renderPostProcessing, with.requiresColorOption, with.requiresDepthOption) = (false, false, CameraOverrideOption.Off, CameraOverrideOption.Off);
            Shader.SetGlobalTexture(Picture, _picture);
        }
    }
}
