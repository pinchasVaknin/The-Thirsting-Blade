using UnityEngine;
using UnityEngine.InputSystem;

namespace Game
{
    /// <summary>F3 shows how smoothly the game runs right now, on this computer.</summary>
    public sealed class FrameMeter : MonoBehaviour
    {
        private readonly float[] _frames = new float[120];
        private readonly FrameTiming[] _timing = new FrameTiming[1];
        private int _count;
        private bool _visible;
        private string _text = "";
        private float _refresh;

        private void Update()
        {
            _frames[_count++ % _frames.Length] = Time.unscaledDeltaTime * 1000f;
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame) _visible = !_visible;
            if (!_visible || Time.unscaledTime < _refresh) return;
            _refresh = Time.unscaledTime + .5f;
            float sum = 0f, worst = 0f;
            foreach (float ms in _frames) { sum += ms; worst = Mathf.Max(worst, ms); }
            FrameTimingManager.CaptureFrameTimings();
            FrameTimingManager.GetLatestTimings(1, _timing);
            _text = $"{_frames.Length * 1000f / sum:0} FPS   worst {worst:0.0} ms   GPU {_timing[0].gpuFrameTime:0.0} ms   CPU {_timing[0].cpuMainThreadFrameTime:0.0} ms";
        }

        private void OnGUI()
        {
            if (_visible) GUI.Label(new Rect(16f, 12f, 700f, 30f), _text);
        }
    }
}
