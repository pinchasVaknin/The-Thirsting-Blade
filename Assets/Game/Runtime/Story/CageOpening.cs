using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Ren opens the cage with his own hands: key, lock and door go where his hands are, once the body stands in its pose. The course is <see cref="Unlocking"/>,
    /// the body <see cref="Posture.Unlocking"/>. Filmed from beside his hands, then from behind him.
    /// </summary>
    [DefaultExecutionOrder(120)] // after the body, before the camera
    public sealed class CageOpening : MonoBehaviour
    {
        /// <summary>How far the door swings, degrees; how wide it is, metres.</summary>
        private const float Swing = 112f, Wide = .97f;
        /// <summary>The bow of the lock springs so long after the key has turned.</summary>
        private const float Springs = .14f;
        /// <summary>How far before the lock he stands, and how far beside it, so that the door passes him.</summary>
        private const float Before = .58f, Beside = .12f;

        private readonly Unlocking _work = new Unlocking();
        private PlayerController _player;
        private Transform _cage, _hinge, _door, _lock, _key, _hand;
        private AudioClip _turns, _creaks;
        private Vector3 _lockAt, _fall;
        private Quaternion _lockWay;
        private float _loose = -1f, _ground, _size;
        private bool _bounced;

        public bool Going => _player != null && _player.Works;

        public static CageOpening On(GameObject owner, AudioClip turns, AudioClip creaks)
        {
            var opening = owner.AddComponent<CageOpening>();
            (opening._turns, opening._creaks) = (turns, creaks);
            opening._cage = StoryPlace.Find("Cage").transform;
            opening._hinge = StoryPlace.Find("CageDoor").transform;
            opening._door = opening._hinge.GetChild(0);
            opening._lock = StoryPlace.Find("CageLock").transform;
            opening._key = StoryPlace.Find("Key").transform;
            opening.enabled = false;
            opening._work.Unlocked += opening.Unlocks;
            opening._work.DoorMoves += () => AudioSource.PlayClipAtPoint(creaks, opening._hinge.position + Vector3.up * .5f, .8f);
            opening._work.DoorOpen += () => opening.Turn(1f);
            return opening;
        }

        /// <summary>The cage as it stands closed and locked, or open with the lock gone, or away.</summary>
        public void Show(bool shown, bool open = false)
        {
            StoryPlace.Find("Cage").Show(shown);
            StoryPlace.Find("CageDoor").Show(shown);
            StoryPlace.Find("CageLock").Show(shown && !open);
            Turn(open ? 1f : 0f);
        }

        private void Turn(float open) => _door.localRotation = Quaternion.Euler(0f, Swing * open, 0f);

        /// <returns>False when he cannot now.</returns>
        public bool Begin(PlayerController player)
        {
            _player = player;
            var body = player.GetComponentInChildren<Animator>();
            _hand = body.GetBoneTransform(HumanBodyBones.RightHand);
            _size = body.transform.lossyScale.y;
            (_lockAt, _lockWay, _loose, _bounced) = (_lock.position, _lock.rotation, -1f, false);
            Vector3 stand = _lockAt + _cage.forward * Before - _cage.right * Beside;
            if (!player.Work(_work, stand, -_cage.forward, Pose, () => Unlocking.Weight(_work.Progress))) return false;
            enabled = true;
            return true;
        }

        /// <summary>The rest is left out: it stands open.</summary>
        public void Finish()
        {
            _work.Finish();
            Lie();
            Turn(1f);
        }

        public void Unlocks()
        {
            AudioSource.PlayClipAtPoint(_turns, _lockAt, 1f);
            _loose = 0f;
            _ground = Physics.Raycast(_lockAt + _cage.forward * .22f, Vector3.down, out RaycastHit hit, 4f, Layers.Scenery, QueryTriggerInteraction.Ignore) ? hit.point.y : _cage.position.y;
            _fall = _cage.forward * .42f;
        }

        /// <summary>The edge of the door where he takes it.</summary>
        private Vector3 Edge(float open)
        {
            float angle = Swing * open * Mathf.Deg2Rad;
            Vector3 at = _hinge.position + (_cage.forward * Mathf.Sin(angle) - _cage.right * Mathf.Cos(angle)) * (Wide - .03f);
            at.y = _player.transform.position.y + 1.13f * _size;
            return at;
        }

        private Vector3 Seen(Vector3 point) => Quaternion.Inverse(_player.transform.rotation) * (point - _player.transform.position) / _size;

        private Vector3 Hole => _lockAt + _lockWay * new Vector3(0f, .006f, .024f);

        private Posture Pose() => Posture.Unlocking(_work.Progress, Seen(Hole), Seen(Edge(Unlocking.Door(_work.Progress))));

        private void LateUpdate()
        {
            if (_loose >= 0f) Falls(Time.deltaTime);
            if (!Going) { if (_loose < 0f || _loose > 2.6f) enabled = false; return; }
            float t = _work.Progress;
            if (t <= 0f) return;
            Turn(Unlocking.Door(t));
            if (_loose >= 0f) return;
            // The key goes with the fist, and where the lock is it goes by the lock.
            StoryPlace key = StoryPlace.Find("Key");
            if (t > Unlocking.Shows * .4f && !key.Shown) key.Show(true);
            float at = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Unlocking.Shows + .07f, Unlocking.In - .06f, t)), into = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Unlocking.In - .06f, Unlocking.In, t));
            Quaternion inHand = Quaternion.LookRotation(Quaternion.AngleAxis(-18f, _player.transform.right) * _player.transform.forward);
            Vector3 fist = _hand.position + _player.transform.forward * .145f * _size;
            Quaternion inLock = Quaternion.LookRotation(-(_lockWay * Vector3.forward), Vector3.up) * Quaternion.Euler(0f, 0f, -88f * Unlocking.Key(t));
            _key.SetPositionAndRotation(Vector3.Lerp(fist, Hole + _lockWay * Vector3.forward * (KeyIn + KeyLong * (1f - into)), at), Quaternion.Slerp(inHand, inLock, at) * KeyTurn);
        }

        /// <summary>How far the bit goes in; how the model of the key lies when it points ahead.</summary>
        private const float KeyIn = .035f, KeyLong = .045f;
        private static readonly Quaternion KeyTurn = Quaternion.Euler(0f, 90f, 0f);

        /// <summary>It drops with the key in it, jumps once and lies.</summary>
        private void Falls(float dt)
        {
            _loose += dt;
            if (_bounced)
            {
                // The key falls out and lies beside it.
                _key.SetPositionAndRotation(Vector3.MoveTowards(_key.position, KeyLies, dt * 1.1f), Quaternion.RotateTowards(_key.rotation, KeyFlat, dt * 520f));
                if (_loose > 2.5f) { Lie(); return; }
            }
            if (_loose < Springs || _fall == Vector3.zero) return;
            Vector3 was = _lock.position;
            _fall += Physics.gravity * dt;
            Vector3 now = was + _fall * dt;
            float low = _ground + .022f;
            if (now.y <= low)
            {
                now.y = low;
                if (_bounced) { _fall = Vector3.zero; now = was; }
                else (_bounced, _fall) = (true, new Vector3(_fall.x * .5f, -_fall.y * .20f, _fall.z * .5f));
            }
            Quaternion turned = Quaternion.RotateTowards(_lock.rotation, Lies, dt * 190f);
            if (!_bounced) _key.position = now + turned * (Quaternion.Inverse(_lock.rotation) * (_key.position - was));
            if (!_bounced) _key.rotation = turned * (Quaternion.Inverse(_lock.rotation) * _key.rotation);
            _lock.SetPositionAndRotation(now, turned);
        }

        private Vector3 KeyLies { get { Vector3 p = _lock.position + _cage.forward * .09f - _cage.right * .07f; p.y = _ground + .006f; return p; } }
        private Quaternion KeyFlat => Quaternion.Euler(0f, _cage.eulerAngles.y + 40f, 0f);
        private Quaternion Lies => Quaternion.LookRotation(Vector3.up, Quaternion.Euler(0f, 35f, 0f) * _cage.right);

        private void Lie()
        {
            if (_fall != Vector3.zero && !_bounced) _lock.position = new Vector3(_lockAt.x, _ground + .022f, _lockAt.z) + _cage.forward * .22f;
            _lock.rotation = Lies;
            _key.SetPositionAndRotation(KeyLies, KeyFlat);
            (_fall, _bounced, _loose) = (Vector3.zero, true, 10f);
        }

        /// <summary>First near his hands, from the side where the door hangs; then behind him, and the boy beyond the opening door.</summary>
        public void Film(Camera view)
        {
            float t = _work.Progress;
            Vector3 right = _cage.right, ahead = _cage.forward, eye, at;
            if (t < Unlocking.Turned + .09f)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / Unlocking.Turned);
                at = _lockAt + ahead * Mathf.Lerp(.13f, .07f, k) + Vector3.down * Mathf.Lerp(.02f, .015f, k);
                eye = at + right * Mathf.Lerp(.80f, .52f, k) + ahead * Mathf.Lerp(.42f, .22f, k) + Vector3.up * Mathf.Lerp(.16f, .10f, k);
                view.fieldOfView = 40f;
            }
            else
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Unlocking.Turned, 1f, t));
                at = _cage.position + Vector3.up * 1.22f + ahead * .75f + right * .05f;
                eye = _lockAt + ahead * Mathf.Lerp(2.2f, 2.05f, k) - right * Mathf.Lerp(1.45f, 1.25f, k) + Vector3.up * Mathf.Lerp(.42f, .36f, k);
                view.fieldOfView = 46f;
            }
            view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
        }
    }
}
