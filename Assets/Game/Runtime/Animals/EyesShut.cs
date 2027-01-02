using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>Ren goes to an animal that lies dead and shuts its eyes: the course of <see cref="LastService"/>, seen from the side. Once they are shut, whoever wants to go on only has to move.</summary>
    public sealed class EyesShut : PlayerController.ILabour
    {
        /// <summary>Metres between the eye and where he kneels; how long he looks for his place.</summary>
        public const float Before = .52f;
        private const float Patience = 9f, Walks = 1.45f;

        private readonly PlayerController _player;
        private readonly Combatant _self;
        private readonly SwordAnimator _body;
        private readonly BeastFighter _beast;
        private readonly CameraRig _rig;
        private readonly Hud _hud;
        private readonly Vector3 _stand, _side;
        private readonly float _size;
        private float _time, _walked;
        private SideShot _shot;

        public EyesShut(PlayerController player, BeastFighter beast, Vector3 side, CameraRig rig, Hud hud)
        {
            (_player, _self, _body, _beast, _rig, _hud, _side) = (player, player.GetComponent<Combatant>(), player.GetComponent<SwordAnimator>(), beast, rig, hud, side);
            _size = player.GetComponentInChildren<Animator>().transform.lossyScale.y;
            _stand = beast.Eye + side * Before;
        }

        public float Progress => _time / LastService.Length;
        /// <summary>The player wanted to go on.</summary>
        public bool CutShort { get; private set; }

        /// <summary>From where he can kneel to it: at the top of its head if there is room, or further round.</summary>
        public static bool Finds(BeastFighter beast, out Vector3 side)
        {
            for (int i = 0; i < 7; i++)
            {
                side = Quaternion.Euler(0f, (i + 1) / 2 * (i % 2 == 0 ? 28f : -28f), 0f) * beast.Crown;
                Vector3 at = beast.Eye + side * (Before + .1f);
                if (HorseGround.At(at, out Vector3 ground, out _) && Mathf.Abs(ground.y - beast.transform.position.y) < .55f
                    && !Physics.CheckCapsule(ground + Vector3.up * .5f, ground + Vector3.up * 1.3f, .28f, Layers.Scenery, QueryTriggerInteraction.Ignore)) return true;
            }
            side = default;
            return false;
        }

        public bool Goes(float dt)
        {
            if (_player.IsAttacked || _self.Fighter.IsDead) { _shot?.Leave(); CutShort = true; return false; }
            Vector3 to = Vector3.ProjectOnPlane(_stand - _self.transform.position, Vector3.up);
            if (_time <= 0f)
            {
                _walked += dt;
                if (_walked > Patience) { CutShort = true; return false; }
                _self.Motor.Move(Vector3.ClampMagnitude(to * 4f, Walks));
                _self.Motor.Face(to.magnitude > .5f ? to : -_side);
                if (to.magnitude > .04f || !_body.Sheathed || Vector3.Angle(_self.transform.forward, -_side) > 3f || _self.Motor.Velocity.magnitude > .1f) return true;
            }
            _shot ??= new SideShot(_rig, _hud, Camera.main, _self, _beast.Self, _beast.Skull, _side);
            _self.Motor.Move(Vector3.zero);
            _self.Motor.Face(-_side);
            _time += dt;
            if (LastService.IsShut(Progress)) _beast.ShutsEyes();
            if (Progress > LastService.Shut && Progress < LastService.Leaves && _player.WantsAway) (CutShort, _time) = (true, LastService.Leaves * LastService.Length);
            if (Progress > LastService.Rises) _shot.Leave();
            if (Progress >= 1f) return false;
            Vector3 eye = Quaternion.Inverse(_self.transform.rotation) * (_beast.Eye - _self.transform.position) / _size;
            (_body.Bends, _body.Seated) = (Posture.ShuttingEyes(Progress, eye), LastService.Weight(Progress));
            return true;
        }
    }
}
