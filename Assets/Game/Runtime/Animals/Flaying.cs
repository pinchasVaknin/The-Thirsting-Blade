using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>Ren skins an animal: knife and pelt go where his hands are. The course is <see cref="Skinning"/>, the body <see cref="Posture.Skinning"/>, begun by <see cref="LastServices"/>.</summary>
    [DefaultExecutionOrder(120)] // after the body, before the camera
    public sealed class Flaying : MonoBehaviour
    {
        /// <summary>Metres from the edge of the animal to where he kneels.</summary>
        private const float Before = .36f;

        [SerializeField] private PlayerController player;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private Hud hud;
        [SerializeField] private GameObject oldKnife, hunterKnife, wolfPelt, bearPelt;
        [SerializeField] private AudioClip cuts, folds;

        private readonly Skinning _work = new Skinning();
        private Combatant _self;
        private Transform _right, _left, _rightKnuckle, _leftKnuckle, _knife, _pelt;
        private BeastFighter _beast;
        private SideShot _shot;
        private float _size;
        private int _heard;
        private bool _dark;
        private Vector3 _side;

        public bool Going => _work.Going;
        public float Progress => _work.Progress;
        /// <summary>For the check: how far the knife is from the hide it cuts.</summary>
        public Transform Knife => _knife;
        public Transform Pelt => _pelt;

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            var body = player.GetComponentInChildren<Animator>();
            _size = body.transform.lossyScale.y;
            (_right, _left) = (body.GetBoneTransform(HumanBodyBones.RightHand), body.GetBoneTransform(HumanBodyBones.LeftHand));
            (_rightKnuckle, _leftKnuckle) = (body.GetBoneTransform(HumanBodyBones.RightMiddleProximal), body.GetBoneTransform(HumanBodyBones.LeftMiddleProximal));
            _work.GrowsDark += () => { _dark = true; hud.FadeOut(); };
            _work.Taken += Takes;
            _work.PutAway += () =>
            {
                if (_pelt != null) Destroy(_pelt.gameObject);
                AudioSource.PlayClipAtPoint(folds, _self.transform.position + Vector3.up * .6f, .4f);
                Spoils got = Spoils.Of(_beast.Body.Kind, Spoils.HasGoodKnife(player.Pack));
                got.GoesInto(player.Pack);
                hud.Found(got.Finds);
            };
        }

        /// <summary>The back of the animal, where there is room to kneel.</summary>
        private bool Finds(BeastFighter beast, out Vector3 stand)
        {
            for (int i = 0; i < 5; i++)
            {
                _side = Quaternion.Euler(0f, (i + 1) / 2 * (i % 2 == 0 ? 22f : -22f), 0f) * beast.Spine;
                if (HorseGround.At(beast.Flank + _side * (beast.Thick + Before), out stand, out _) && Mathf.Abs(stand.y - beast.transform.position.y) < .3f
                    && !Physics.CheckCapsule(stand + Vector3.up * .5f, stand + Vector3.up * 1.3f, .28f, Layers.Scenery, QueryTriggerInteraction.Ignore)) return true;
            }
            stand = default;
            return false;
        }

        /// <returns>False when there is no room for it.</returns>
        public bool Begin(BeastFighter beast)
        {
            if (_work.Going || !Finds(beast, out Vector3 stand)) return false;
            _beast = beast;
            if (!player.Work(_work, stand, -_side, Pose, () => Skinning.Weight(_work.Progress))) return false;
            (_heard, _dark) = (0, false);
            return true;
        }

        /// <summary>It is dark: the greater part of the work is done.</summary>
        private void Takes()
        {
            hud.Darken();
            _beast.Flay();
            if (_beast.Body.Kind == BeastKind.Bear) player.Pack.Empties(BearHunt.Pelt, 0);
            if (_knife != null) Destroy(_knife.gameObject);
            _pelt = Instantiate(_beast.Body.Kind == BeastKind.Bear ? bearPelt : wolfPelt, transform).transform;
        }

        private void Update()
        {
            if (!_work.Going) { if (_shot != null || _knife != null || _pelt != null || _dark) Ends(); return; }
            if (GameTime.Paused) return;
            if (player.IsAttacked || _self.Fighter.IsDead || _work.CanLeave && (player.Intent.Move.sqrMagnitude > .1f || player.Intent.Dodge)) { _work.Leave(); return; }
            float t = _work.Progress;
            if (t <= 0f) return;
            _shot ??= new SideShot(cameraRig, hud, Camera.main, _self, _beast.Self, _beast.Middle, _side);
            if (_knife == null && t < Skinning.Done) _knife = Instantiate(Spoils.HasGoodKnife(player.Pack) ? hunterKnife : oldKnife, transform).transform;
            if (_dark && t > Skinning.Shows) { _dark = false; hud.FadeIn(); }
            if (t > Skinning.Rises) _shot.Leave();
            int stroke = Mathf.FloorToInt((t - Skinning.Cuts) / (Skinning.Darkens - Skinning.Cuts) * Skinning.Strokes) + 1;
            if (stroke > _heard && stroke <= Skinning.Strokes) { _heard = stroke; AudioSource.PlayClipAtPoint(cuts, _beast.Flank, .5f); }
        }

        private void Ends()
        {
            _shot?.Leave();
            if (_knife != null) Destroy(_knife.gameObject);
            if (_pelt != null) Destroy(_pelt.gameObject);
            if (_dark) hud.FadeIn();
            (_shot, _knife, _pelt, _dark) = (null, null, null, false);
        }

        private Vector3 Seen(Vector3 point) => Quaternion.Inverse(player.transform.rotation) * (point - player.transform.position) / _size;

        private Posture Pose() => Posture.Skinning(_work.Progress, Seen(_beast.Flank + _side * (_beast.Thick * .45f) + Vector3.up * (_beast.Thick * .82f)), _beast.Body.Kind == BeastKind.Bear ? .165f : .125f);

        private void LateUpdate()
        {
            if (!_work.Going) return;
            Vector3 ahead = player.transform.forward, right = player.transform.right;
            if (_knife != null)
            {
                // The handle across the palm, the point ahead and down.
                Vector3 grip = Vector3.Lerp(_right.position, _rightKnuckle.position, .82f) + Vector3.down * .022f * _size;
                _knife.SetPositionAndRotation(grip, Quaternion.LookRotation(-(ahead * .62f - right * .55f + Vector3.down * .56f), Vector3.up) * Quaternion.Euler(0f, 0f, 90f));
                _knife.position += _knife.rotation * Vector3.back * .055f; // held by the middle of its handle
            }
            if (_pelt == null) return;
            Vector3 a = Vector3.Lerp(_left.position, _leftKnuckle.position, .7f), b = Vector3.Lerp(_right.position, _rightKnuckle.position, .7f);
            _pelt.SetPositionAndRotation((a + b) * .5f + Vector3.up * .012f, Quaternion.LookRotation(Vector3.Cross(b - a, Vector3.up), Vector3.up));
        }
    }
}
