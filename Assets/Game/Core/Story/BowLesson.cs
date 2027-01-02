namespace Game.Core
{
    public enum LessonOfTheBow { Before, Asks, Explains, Breathes, Shoots, Learned }

    /// <summary>
    /// Matahei teaches Ren to hold his breath: when Ren comes back to him another time, for money or for a whole wolf pelt. First he only holds it, then he hits the round of straw with it three times.
    /// The words are ours.
    /// </summary>
    public sealed class BowLesson
    {
        public const int Price = 25, Hits = 3;
        /// <summary>Real seconds he has to hold it the first time. And how far away from the straw he has to stand, metres.</summary>
        public const float HeldLong = 1.6f, FarEnough = 13f;

        private float _held;

        public LessonOfTheBow Stage { get; private set; }
        public int Hit { get; private set; }

        public void Learned() => Stage = LessonOfTheBow.Learned;
        public void Asks() { if (Stage == LessonOfTheBow.Before) Stage = LessonOfTheBow.Asks; }
        public void IsPaid() { if (Stage == LessonOfTheBow.Asks) Stage = LessonOfTheBow.Explains; }
        public void HasExplained() { if (Stage == LessonOfTheBow.Explains) Stage = LessonOfTheBow.Breathes; }

        /// <returns>What he says to it, or null.</returns>
        public string Tick(float dt, bool holds)
        {
            if (Stage != LessonOfTheBow.Breathes) return null;
            _held = holds ? _held + dt : 0f;
            if (_held < HeldLong) return null;
            Stage = LessonOfTheBow.Shoots;
            return "There. Now you see it. Let it go while you still hold, and the straw is yours.";
        }

        /// <summary>An arrow of his has come to rest.</summary>
        /// <param name="held">He held his breath when he let it go.</param>
        /// <param name="met">It sticks in the straw.</param>
        public string IsShot(bool held, bool met, float metres)
        {
            if (Stage != LessonOfTheBow.Shoots) return null;
            if (!held) return met ? "Luck. You breathed. Again, and hold it." : "You breathed, and the arrow with you. Hold it first.";
            if (!met) return "The breath was right. The eye was elsewhere. Again.";
            if (metres < FarEnough) return "From there my grandmother hits it. Go further back.";
            if (++Hit < Hits) return Hit == 1 ? "Yes. Do not be pleased. Again." : "Again. Once is the wind, twice is luck.";
            Stage = LessonOfTheBow.Learned;
            return "Three. A deer would not have heard you. I have nothing more to show you there.";
        }

        public const string PayCoins = "E  Pay him 25 mon", PayPelt = "E  Give him a wolf pelt";
        public const string HowToHold = "Draw fully, then Shift  Hold your breath", HowToShoot = "Shift  Hold your breath, and hit the straw";
        public const string TakeThese = "No arrows? Take these. They are crooked, but so is the straw.";

        public static Dialogue Invites => Dialogue.Of(@"Matahei: You again. Good. I can stand straight, as you see. Nearly.
Matahei: I said there are things about a bow that nobody showed you. You draw well, and then you breathe, and the point goes up and down like a boat.
Ren: Show me.
Matahei: Twenty-five mon. The leg keeps me from hunting, and rice does not ask why. A whole wolf pelt will do as well.");

        public static Dialogue NoBow => Dialogue.Of(@"Matahei: I would show you something. But not without a bow on your back.
Ren: I will find one.
Matahei: There are men on this road who carry one and should not.");

        public static Dialogue Shows => Dialogue.Of(@"Matahei: See the round of straw, down the path? That is a deer. It has ears.
Matahei: Draw until the string is at your cheek. Then stop breathing. Not before, or it will not last.
Ren: And then?
Matahei: Then everything is slow, and the straw comes to you. But your heart runs. When it runs too fast you must let go, one or the other.
Matahei: First only hold it. Do not shoot.");
    }
}
