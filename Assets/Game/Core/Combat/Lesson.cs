using System;

namespace Game.Core
{
    /// <summary>What the straw man teaches, in this order.</summary>
    public enum LessonStep { Hold, Above, Across, Thrust, Flow, PullBack, Guard, Dodge, Learned }

    /// <summary>
    /// The sword lesson: one thing at a time, each done a few times with the sword itself. Only what the blade really did counts, never a key.
    /// It says nothing about how it looks; whoever plays it reports what happened.
    /// </summary>
    public sealed class Lesson
    {
        /// <summary>How long what is learned stays on the screen before the next thing, seconds.</summary>
        public const float Rests = 1.3f;
        private const float Near = 40f, HeldFor = .12f, FarOut = .6f;

        private int _sides;
        private int _side = -1;
        private float _held, _rest;

        public LessonStep Step { get; private set; }
        /// <summary>How often it is done already.</summary>
        public int Count { get; private set; }
        public int Needed => NeededFor(Step);
        /// <summary>Done, and the next has not come yet.</summary>
        public bool Resting => _rest > 0f;
        public bool IsOver => Step == LessonStep.Learned;
        /// <summary>The straw man strikes now and then.</summary>
        public bool WantsBlows => !Resting && (Step == LessonStep.Guard || Step == LessonStep.Dodge || Step == LessonStep.Learned);
        /// <summary>Something has just been done as it should be.</summary>
        public event Action Did;

        public static int NeededFor(LessonStep step)
        {
            switch (step)
            {
                case LessonStep.Hold: return 4;
                case LessonStep.Guard: return 3;
                case LessonStep.Learned: return 0;
                default: return 2;
            }
        }

        public void Tick(float deltaTime)
        {
            if (_rest <= 0f || (_rest -= deltaTime) > 0f) return;
            Step++;
            (Count, _sides, _side, _held) = (0, 0, -1, 0f);
        }

        /// <summary>Where the blade is held in this frame, and how far from the middle, 0..1.</summary>
        public void Held(BladeLine line, float extent, float deltaTime)
        {
            if (Step != LessonStep.Hold || Resting) return;
            int side = -1;
            for (int i = 0; i < 4; i++) if (extent >= FarOut && BladeLine.Gap(line, BladeLine.At(i * 90f)) <= Near) side = i;
            _held = side == _side ? _held + deltaTime : 0f;
            _side = side;
            if (side >= 0 && _held >= HeldFor) DoneOnce(side);
        }

        /// <summary>A cut or thrust has reached the straw man.</summary>
        /// <param name="flow">How many cuts flowed into this one.</param>
        public void Landed(BladeLine line, int flow)
        {
            if (Resting) return;
            switch (Step)
            {
                case LessonStep.Above when !line.IsThrust && BladeLine.Gap(line, BladeLine.Overhead) <= Near: Done(); break;
                case LessonStep.Across when !line.IsThrust && BladeLine.Gap(line, BladeLine.Right) <= Near: DoneOnce(1); break;
                case LessonStep.Across when !line.IsThrust && BladeLine.Gap(line, BladeLine.Left) <= Near: DoneOnce(3); break;
                case LessonStep.Thrust when line.IsThrust: Done(); break;
                case LessonStep.Flow when flow > 0: Done(); break;
            }
        }

        /// <summary>A cut was begun and taken back into the guard.</summary>
        public void PulledBack() => DoneIn(LessonStep.PullBack);

        /// <summary>The blade has stopped the arm of the straw man.</summary>
        public void Stopped() => DoneIn(LessonStep.Guard);

        /// <summary>The arm came round and met nobody, because he sprang out of its way.</summary>
        public void Avoided() => DoneIn(LessonStep.Dodge);

        private void DoneIn(LessonStep step) { if (Step == step && !Resting) Done(); }

        /// <summary>The same side counts only once.</summary>
        private void DoneOnce(int side)
        {
            if ((_sides & 1 << side) != 0) return;
            _sides |= 1 << side;
            Done();
        }

        private void Done()
        {
            Count++;
            if (Count >= Needed) _rest = Rests;
            Did?.Invoke();
        }
    }

    /// <summary>What the lesson says.</summary>
    public static class LessonWords
    {
        public const string Begin = "E  Practise with the wooden sword", End = "E  Put the wooden sword back", Place = "Practice house", RunDown = "The stone is down", WindAgain = "Put the sword back, and wind him up again.";

        public static string Title(LessonStep step)
        {
            switch (step)
            {
                case LessonStep.Hold: return "Hold the sword";
                case LessonStep.Above: return "Cut from above";
                case LessonStep.Across: return "Cut from the side";
                case LessonStep.Thrust: return "Thrust";
                case LessonStep.Flow: return "Let one cut lead into the next";
                case LessonStep.PullBack: return "Pull back a cut";
                case LessonStep.Guard: return "Stop a blow";
                case LessonStep.Dodge: return "Get out of the way";
                default: return "That is all the straw man can teach";
            }
        }

        public static string How(LessonStep step)
        {
            switch (step)
            {
                case LessonStep.Hold: return "The mouse is your sword hand. Lead the blade up, right, down and left.";
                case LessonStep.Above: return "Hold the left button and sweep the mouse down.";
                case LessonStep.Across: return "Hold the left button and sweep across: once from the right, once from the left.";
                case LessonStep.Thrust: return "A quick click of the left button, without moving the mouse.";
                case LessonStep.Flow: return "Where a cut ends, the next one begins. Sweep one way, and at once back again.";
                case LessonStep.PullBack: return "Begin a cut, and press the right button before it falls. He believes it is coming.";
                case LessonStep.Guard: return "Stand in the ring. His arm comes round: hold the blade where the small mark shows.";
                case LessonStep.Dodge: return "When his arm comes round, press Space.";
                default: return "The rest is practice. Stay as long as you like.";
            }
        }
    }
}
