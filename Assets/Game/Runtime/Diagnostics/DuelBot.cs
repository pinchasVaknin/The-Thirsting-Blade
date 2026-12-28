using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>Fights as a player would, with the buttons and the mouse a player has. For self-play and for playing the story through.</summary>
    public sealed class DuelBot
    {
        private readonly PlayerController _player;
        private readonly Combatant _self;
        private readonly DuelBrain _brain;
        private BladeLine _sweep;
        private float _sweepLeft;

        public DuelBot(PlayerController player, int seed)
        {
            _player = player;
            _self = player.GetComponent<Combatant>();
            _brain = new DuelBrain(new DuelStyle { GuardSkill = .8f }, seed);
        }

        public PlayerIntent Fight()
        {
            var intent = new PlayerIntent();
            DuelIntent duel = _brain.Tick(Time.deltaTime, _self.Fighter, _self.Target.Fighter, _self.DistanceTo(_self.Target));
            intent.Move = new Vector2(duel.Sidestep, duel.Advance);
            intent.Thrust = duel.Strike.HasValue && duel.Strike.Value.IsThrust;
            if (duel.Strike.HasValue && !intent.Thrust) { _sweep = duel.Strike.Value; _sweepLeft = .11f; }
            intent.Grip = _sweepLeft > 0f;
            intent.Look = intent.Grip ? -Point(_sweep) * (55f * Time.unscaledDeltaTime) : duel.Guard.HasValue ? CarryTo(duel.Guard.Value) : Vector2.zero;
            _sweepLeft -= Time.unscaledDeltaTime;
            return intent;
        }

        private static Vector2 Point(BladeLine line) => new Vector2(Mathf.Sin(line.Angle * Mathf.Deg2Rad), Mathf.Cos(line.Angle * Mathf.Deg2Rad));

        /// <summary>Mouse movement that brings the blade to a side at the speed of a quick human hand.</summary>
        private Vector2 CarryTo(BladeLine side)
        {
            SwordHand hand = _player.Hand;
            return Vector2.ClampMagnitude((Point(side) * .9f - Point(hand.Held) * hand.Extent) * 6f, 60f * Time.unscaledDeltaTime);
        }
    }
}
