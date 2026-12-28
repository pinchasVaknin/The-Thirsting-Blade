using UnityEngine;

namespace Game
{
    /// <summary>A horse that stands and rests: it breathes, flicks its ears and tail, and now and then lowers its head to the hay or lifts it to look at who comes.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class Horse : MonoBehaviour
    {
        /// <summary>It looks up at whoever comes so near, metres; beyond this nobody sees it move.</summary>
        private const float Notices = 7f, Unseen = 70f;

        [SerializeField] private Transform chest, neck, head;
        [SerializeField] private Transform[] ears, tail;
        [SerializeField] private Renderer[] skins;

        private readonly Quaternion[] _still = new Quaternion[8];
        private Transform[] _joints;
        private Vector3 _chest;
        private float _time, _nod, _nodGoal, _next, _turn, _swish, _swishAt, _flick, _flickAt;
        private int _ear;

        private void Awake()
        {
            _joints = new[] { neck, head, ears[0], ears[1], tail[0], tail[1], tail[2] };
            for (int i = 0; i < _joints.Length; i++) _still[i] = _joints[i].localRotation;
            _chest = chest.localScale;
        }

        private bool Seen()
        {
            foreach (Renderer skin in skins) if (skin.isVisible) return true;
            return false;
        }

        private void LateUpdate()
        {
            if (GameTime.Paused || !Seen()) return;
            Transform eye = VillagerMind.Stranger;
            float dt = Time.deltaTime, far = eye != null ? Vector3.Distance(eye.position, head.position) : float.MaxValue;
            if (far > Unseen) return;
            _time += dt;
            bool looks = far < Notices;
            if (looks) _nodGoal = -16f;
            else if (_time > _next)
            {
                _nodGoal = Random.value < .45f ? 38f : Random.Range(-4f, 8f);
                _next = _time + Random.Range(4f, 11f);
            }
            float turn = 0f;
            if (looks)
            {
                Vector3 to = Quaternion.Inverse(transform.rotation) * (eye.position - transform.position);
                turn = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -38f, 38f);
            }
            _nod = Mathf.Lerp(_nod, _nodGoal, 1f - Mathf.Exp(-dt * 1.3f));
            _turn = Mathf.Lerp(_turn, turn, 1f - Mathf.Exp(-dt * 1.6f));
            if (_time > _swishAt) { _swish = 1f; _swishAt = _time + Random.Range(2.5f, 8f); }
            if (_time > _flickAt) { _flick = 1f; _ear = Random.Range(0, 2); _flickAt = _time + Random.Range(1.2f, 5f); }
            _swish = Mathf.MoveTowards(_swish, 0f, dt * .55f);
            _flick = Mathf.MoveTowards(_flick, 0f, dt * 4.5f);

            float breath = Mathf.Sin(_time * 1.35f), chews = Mathf.Clamp01((_nod - 20f) / 12f) * Mathf.Sin(_time * 7f);
            chest.localScale = _chest * (1f + .011f * breath);
            Quaternion side = Quaternion.AngleAxis(_turn * .55f, Vector3.up), ahead = transform.rotation;
            Set(0, ahead * side * Quaternion.AngleAxis(_nod * .62f + .6f * breath, Vector3.right));
            Set(1, ahead * Quaternion.AngleAxis(_turn * .45f, Vector3.up) * Quaternion.AngleAxis(_nod * .30f + 1.1f * chews, Vector3.right));
            for (int i = 0; i < 2; i++)
            {
                float flick = i == _ear ? Mathf.Sin(_flick * Mathf.PI) : 0f;
                Set(2 + i, ahead * Quaternion.AngleAxis((i == 0 ? -1f : 1f) * (26f * flick + 5f * Mathf.Sin(_time * .7f + i)), Vector3.up) * Quaternion.AngleAxis(looks ? 8f : -10f * flick, Vector3.right));
            }
            float sway = 26f * Mathf.Sin(_swish * Mathf.PI * 3f) * Mathf.Sin(_swish * Mathf.PI);
            for (int i = 0; i < 3; i++) Set(4 + i, ahead * Quaternion.AngleAxis(sway * (.4f + .35f * i) + 1.6f * Mathf.Sin(_time * .9f - i * .7f), Vector3.forward));
        }

        /// <summary>Turns a joint from how it stands, about axes of the world as the horse stands in it.</summary>
        private void Set(int joint, Quaternion turn)
        {
            Transform t = _joints[joint];
            t.localRotation = _still[joint];
            t.rotation = turn * Quaternion.Inverse(transform.rotation) * t.rotation;
        }
    }
}
