using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// The works that turn the straw man: a handle lifts a stone; the stone, sinking, pulls the shaft in the floor round, and that the round piece of floor he stands on.
    /// Its places are those of practice_house() in make_village.py; its forward points from the axle to the straw man.
    /// </summary>
    [DefaultExecutionOrder(106)] // after the straw man
    public sealed class Winder : MonoBehaviour
    {
        /// <summary>From the straw man to the axle: which way, seen from the front of the house, and how far; how high the axle lies over the floor.</summary>
        public const float Way = 43f, Far = 2.45f, High = 1.0f;
        /// <summary>How long the handle is, and where along the axle it is held.</summary>
        private const float Arm = .15f, Held = .42f;
        /// <summary>How far before the end of the handle he stands, and how far beside the axle, so that it goes round before his right shoulder.</summary>
        private const float Before = .42f, Beside = .13f;
        private const float ShaftHigh = -.012f, BeamHigh = 2.44f, Low = 1.95f, Top = .30f;
        /// <summary>For one blow it sinks so much of its way.</summary>
        private const float Blow = 1f / 40f;
        private const float ShaftTurns = 5.5f, Creaks = 55f;

        [SerializeField] private StrawMan man;
        [SerializeField] private Transform crank, shaft, table, weight, rope;
        [SerializeField] private AudioClip creak, knock;

        private readonly Winding _work = new Winding();
        private PlayerController _player;
        private float _size, _wound, _shown, _crank, _angle, _spun, _clicked, _winds, _from;

        /// <summary>The stone hangs high enough for another blow.</summary>
        public bool Drives => _wound > 0f;
        public bool Going => _player != null && _player.Works;
        /// <summary>One for everything that is seen of it: 0 the stone is down, 1 it is up.</summary>
        public float Wound => _wound;

        private void Awake() => _work.Wound += () => _wound = 1f;

        private void Start()
        {
            man.Winder = this;
            _angle = man.Angle;
            Lay();
        }

        public void Struck() => _wound = Mathf.Max(0f, _wound - Blow);

        /// <summary>Ren walks to the handle and winds.</summary>
        /// <returns>False when he cannot now.</returns>
        public bool Begin(PlayerController player)
        {
            _player = player;
            _size = player.GetComponentInChildren<Animator>().transform.lossyScale.y;
            (_winds, _from) = (0f, _wound);
            Vector3 stand = transform.position + transform.forward * (Held + Before) + transform.right * Beside;
            stand.y = player.transform.position.y;
            return player.Work(_work, stand, -transform.forward, Pose, () => Winding.Weight(_work.Progress));
        }

        /// <summary>He never got there, or nobody wants to watch: it is wound up all the same.</summary>
        public void Finish() { _work.Finish(); _wound = 1f; }

        private Posture Pose()
        {
            // The handle is where it will be when he is seen: he is posed before it is turned.
            float crank = _crank + (Winding.Round(_work.Progress) - _winds) * 360f;
            Vector3 handle = transform.position + Vector3.up * High + transform.forward * Held + Quaternion.AngleAxis(crank, transform.forward) * Vector3.up * Arm;
            return Posture.Winding(_work.Progress, Quaternion.Inverse(_player.transform.rotation) * (handle - _player.transform.position) / _size);
        }

        /// <summary>Where he holds the handle, seen from where he stands, after so many degrees.</summary>
        public static Vector3 Handle(float crank) => new Vector3(Beside, High, Before) + Quaternion.AngleAxis(-crank, Vector3.forward) * Vector3.up * Arm;

        private void LateUpdate()
        {
            if (GameTime.Paused) return;
            float dt = Time.deltaTime;
            if (Going && _work.Progress > 0f)
            {
                float round = Winding.Round(_work.Progress), more = round - _winds;
                _winds = round;
                _crank = Mathf.Repeat(_crank + more * 360f, 360f);
                _wound = Mathf.Max(_wound, Mathf.Lerp(_from, 1f, round / Winding.Rounds));
                man.Turn(more * 360f / Winding.Rounds); // once round while the stone goes up
            }
            _shown = Mathf.MoveTowards(_shown, _wound, dt * (Going ? 4f : .12f));
            float angle = man.Angle, by = Mathf.DeltaAngle(_angle, angle);
            _angle = angle;
            _spun = Mathf.Repeat(_spun + by * ShaftTurns, 360f);
            _clicked += Mathf.Abs(by);
            if (_clicked > Creaks)
            {
                _clicked = 0f;
                bool blow = Mathf.Abs(by) > dt * 220f;
                AudioSource.PlayClipAtPoint(blow ? knock : creak, transform.position + Vector3.up * .5f, blow ? .30f : .45f);
            }
            Lay();
        }

        private void Lay()
        {
            crank.localRotation = Quaternion.Euler(0f, 0f, _crank);
            crank.localPosition = Vector3.up * High;
            shaft.localPosition = Vector3.up * ShaftHigh;
            shaft.localRotation = Quaternion.Euler(0f, 0f, _spun);
            table.localPosition = Vector3.forward * Far;
            table.rotation = Quaternion.Euler(0f, _angle, 0f);
            float down = Mathf.Lerp(Low, Top, _shown);
            rope.localPosition = new Vector3(Aside, BeamHigh - .12f, -.16f);
            rope.localScale = new Vector3(1f, down, 1f);
            weight.localPosition = rope.localPosition + Vector3.down * down;
        }

        /// <summary>On which side of the beam the stone hangs.</summary>
        private const float Aside = .215f;
    }
}
