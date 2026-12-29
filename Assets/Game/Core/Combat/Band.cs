using System;

namespace Game.Core
{
    /// <summary>What the leader of a band does while his men fight.</summary>
    public enum LeaderOrder { Watches, Shoots, PutsBowAway, Fights, Out }

    /// <summary>
    /// How a band fights: all but the leader at once. He only watches, until the first of them is out of the fight; then he shoots, whoever is in the way.
    /// When the last of them is out he puts the bow on his back and draws his sword. Struck before that he does so at once.
    /// </summary>
    public sealed class Band
    {
        private int _standing, _men;
        private readonly bool _led, _atOnce;

        /// <param name="men">Without the leader.</param>
        /// <param name="led">False: nobody leads them, and nobody shoots.</param>
        /// <param name="atOnce">The leader is an archer who shoots as soon as they attack.</param>
        public Band(int men, bool led = true, bool atOnce = false)
        {
            (_led, _atOnce) = (led, atOnce);
            if (men < 1) throw new ArgumentOutOfRangeException(nameof(men));
            _men = _standing = men;
        }

        public LeaderOrder Leader { get; private set; }
        /// <summary>So many of his men still fight.</summary>
        public int Standing => _standing;
        public bool IsOver => (Leader == LeaderOrder.Out || !_led) && _standing == 0;

        public event Action<LeaderOrder> Ordered;
        /// <summary>Nobody is left to fight.</summary>
        public event Action Over;

        /// <summary>One of the men is wounded or dead.</summary>
        public void ManOut()
        {
            if (_standing == 0) return;
            _standing--;
            if (!_led) { }
            else if (Leader == LeaderOrder.Watches && _standing > 0) Order(LeaderOrder.Shoots);
            else if (_standing == 0 && Leader < LeaderOrder.PutsBowAway) Order(LeaderOrder.PutsBowAway);
            if (IsOver) Over?.Invoke();
        }

        /// <summary>They have seen him and come at him.</summary>
        public void Attacks() { if (_led && _atOnce && Leader == LeaderOrder.Watches) Order(LeaderOrder.Shoots); }

        /// <summary>Steel has come too near for a bow.</summary>
        public void LeaderPressed() { if (Leader < LeaderOrder.PutsBowAway) Order(LeaderOrder.PutsBowAway); }

        /// <summary>The bow hangs on his back.</summary>
        public void BowIsAway() { if (Leader == LeaderOrder.PutsBowAway) Order(LeaderOrder.Fights); }

        public void LeaderOut()
        {
            if (Leader == LeaderOrder.Out) return;
            Order(LeaderOrder.Out);
            if (IsOver) Over?.Invoke();
        }

        public void Begin() => (_standing, Leader) = (_men, LeaderOrder.Watches);

        private void Order(LeaderOrder order)
        {
            Leader = order;
            Ordered?.Invoke(order);
        }
    }
}
