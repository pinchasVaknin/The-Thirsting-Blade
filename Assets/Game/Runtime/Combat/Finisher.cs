using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Ren kills a beaten man who lies before him: a step to his side, the sword turned in the hands like a knife, up with the point down, and driven through him into the ground.
    /// Who sits bound at the cart gets it from the front, without the turning of the hands. It stays there while it drinks, seen from the side (<see cref="SideShot"/>); whoever wants to go on sooner only has to move.
    /// </summary>
    public sealed class Finisher : PlayerController.ILabour
    {
        /// <summary>Metres from the middle of the man to Ren, how deep the point goes behind the middle of the chest, and how long he looks for his place.</summary>
        private const float Beside = .70f, Deep = .13f, Patience = 3f, Bends = .08f, Before = 1.0f, ThroughHim = .10f, Leaves = .15f;

        private readonly Combatant _self;
        private readonly SwordAnimator _body;
        private readonly PlayerController _player;
        private readonly Bandit _man;
        private readonly SwordThirst _thirst;
        private readonly Transform _chest;
        private readonly CameraRig _rig;
        private readonly Hud _hud;
        private readonly Vector3 _side;
        private readonly bool _sits;
        private readonly float _away;
        private float _walks, _time = -1f, _out = -1f;
        private bool _done;
        private SideShot _shot;

        public Finisher(PlayerController player, SwordAnimator body, Bandit man, SwordThirst thirst, CameraRig rig, Hud hud)
        {
            (_player, _self, _body, _man, _thirst, _rig, _hud) = (player, player.GetComponent<Combatant>(), body, man, thirst, rig, hud);
            _chest = man.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.UpperChest);
            Vector3 across = Flat(man.transform.right).normalized;
            _sits = man.Sits;
            _away = _sits ? Before : Beside;
            _side = _sits ? Flat(man.SeatWay * Vector3.forward).normalized : Vector3.Dot(player.transform.position - _chest.position, across) < 0f ? -across : across;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        public bool Goes(float dt)
        {
            Vector3 at = _self.transform.position, to = Flat(_chest.position + _side * _away - at);
            _self.SwordDrawn = true;
            _body.LooksAt = _chest.position;
            _self.Motor.Face(-_side);
            _self.Motor.Move(_time < Finishing.Up ? Vector3.ClampMagnitude(to * 4.5f, 1.4f) : Vector3.zero);
            if (_time < 0f)
            {
                _walks += dt;
                if (_body.IsReady && to.magnitude < .3f && Vector3.Angle(_self.transform.forward, -_side) < 30f || _walks > Patience) _time = _sits ? Finishing.Lifts : 0f;
                else return true;
            }
            _shot ??= new SideShot(_rig, _hud, Camera.main, _self, _man.Self, _chest, _side);
            _time += dt;
            if (_time >= Finishing.In && !_done)
            {
                _done = _thirst.InHim = true;
                _self.Finish(_man.Self, _chest.position + (_sits ? _side : Vector3.up) * .1f);
            }
            float inside = _time - Finishing.In;
            if (_out < 0f && inside > Finishing.Least && (_player.WantsAway || _thirst.Sated || inside > Finishing.Longest)) { _out = 0f; _thirst.InHim = false; }
            if (_out >= 0f) _out += dt;
            if (_out > Leaves) _shot.Leave();

            float raised = _out < 0f ? Finishing.Raised(_time) : Finishing.Drawn(_out) * .8f, over = _out < 0f ? Finishing.Lifted(_time) : 1f - Finishing.Ended(_out);
            Vector3 wound = Quaternion.Inverse(_self.transform.rotation) * (_chest.position - at);
            _body.Crouches = Mathf.Lerp(Bends, 0f, raised);
            if (_sits)
            {
                float back = _out < 0f ? raised * over + (1f - over) * .5f : raised;
                _body.Wields = SwordPoses.StabAhead(wound, ThroughHim, _self.Definition.weapon.bladeLength, _time < Finishing.Up ? back : raised);
                if (_out < Finishing.Out) return true;
                (_body.Wields, _body.LooksAt, _body.Crouches) = (null, null, 0f);
                return false;
            }
            _body.Knife = _out < 0f ? Finishing.Knife(_time) : 1f - Finishing.Ended(_out);
            _body.Wields = SwordPose.Blend(SwordPoses.Changing, SwordPoses.Stab(wound, Deep, _self.Definition.weapon.bladeLength, raised), over);
            if (_out < Finishing.Out + Finishing.Back) return true;
            (_body.Wields, _body.LooksAt, _body.Crouches, _body.Knife) = (null, null, 0f, 0f);
            return false;
        }
    }
}
