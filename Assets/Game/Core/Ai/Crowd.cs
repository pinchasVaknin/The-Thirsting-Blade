using System;

namespace Game.Core
{
    /// <summary>
    /// How a man sees a fight in which he is not alone: is a comrade in the way of his blade, is he looked at, which way round gets him clear.
    /// Nobody waits for his turn; they only try not to cut each other, and to come from where nobody looks. Places are on the ground, x to the right and z ahead.
    /// </summary>
    public struct Crowd
    {
        /// <summary>A comrade nearer than this to the line of the cut is in danger, metres; and so near beside him that a swing reaches him.</summary>
        private const float Line = .55f, Elbow = 1.0f;
        /// <summary>Seen from the opponent, two of them want to be at least so far apart, degrees; and once they are, they leave it at that.</summary>
        private const float Apart = 95f, Enough = 120f;
        private const float Looks = 70f; // degrees to each side that the opponent has his eyes on

        private readonly float _x, _z, _foeX, _foeZ;
        private readonly float _distance, _toX, _toZ, _bearing;
        private bool _blocked;
        private float _room, _nearest, _side;
        private readonly bool _faced;

        /// <param name="x">Where he stands.</param>
        /// <param name="foeX">Where the opponent stands.</param>
        /// <param name="foeYaw">Where the opponent looks, degrees from z towards x.</param>
        public Crowd(float x, float z, float foeX, float foeZ, float foeYaw)
        {
            (_x, _z, _foeX, _foeZ) = (x, z, foeX, foeZ);
            (_blocked, _room, _nearest, _side) = (false, float.MaxValue, 360f, 0f);
            float dx = foeX - x, dz = foeZ - z;
            _distance = (float)Math.Sqrt(dx * dx + dz * dz);
            (_toX, _toZ) = _distance > .001f ? (dx / _distance, dz / _distance) : (0f, 1f);
            _bearing = Yaw(-dx, -dz);
            _faced = Math.Abs(Turn(foeYaw, _bearing)) <= Looks;
        }

        /// <summary>One of his own who still fights stands here.</summary>
        public void Comrade(float x, float z)
        {
            float dx = x - _x, dz = z - _z, away = (float)Math.Sqrt(dx * dx + dz * dz);
            _room = Math.Min(_room, away);
            float ahead = dx * _toX + dz * _toZ, beside = Math.Abs(dx * _toZ - dz * _toX);
            if (ahead > 0f && ahead < _distance + .3f && beside < Line || away < Elbow && ahead > -.2f) _blocked = true;
            float gap = Turn(Yaw(x - _foeX, z - _foeZ), _bearing); // from the comrade to him, seen from the opponent
            if (Math.Abs(gap) >= _nearest) return;
            _nearest = Math.Abs(gap);
            _side = gap >= 0f ? 1f : -1f;
        }

        /// <param name="moving">He is already on his way round: he goes a little further than he must.</param>
        public DuelSight See(bool moving = false) => new DuelSight
        {
            Distance = _distance, Faced = _faced, Blocked = _blocked, Room = _room,
            // Seen from the opponent he goes on clockwise, which is to his own left when he looks at him.
            WayRound = _nearest < (moving ? Enough : Apart) || _blocked ? -_side : 0f
        };

        private static float Yaw(float x, float z) => (float)(Math.Atan2(x, z) * 180d / Math.PI);

        private static float Turn(float from, float to)
        {
            float d = (to - from) % 360f;
            return d > 180f ? d - 360f : d < -180f ? d + 360f : d;
        }
    }
}
