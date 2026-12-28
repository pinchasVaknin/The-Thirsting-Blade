using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>One thing Ren has to do, and where. Two with the same name are the same task a step further on.</summary>
    public sealed class Task
    {
        public Task(string name, string words, string where, string done = null) => (Name, Words, Where, Done) = (name, words, where, done ?? words);

        public string Name { get; }
        public string Words { get; }
        /// <summary>The words when it is done and struck through.</summary>
        public string Done { get; }
        /// <summary>A smaller line below.</summary>
        public string Where { get; }
    }

    /// <summary>What there is to do now in the first chapter: at most two things, nothing where the way is plain or the story plays by itself.</summary>
    public static class Tasks
    {
        private const string House = "The big farmhouse, east of the well", Smithy = "The smithy, west of the well";

        private static readonly Task
            ToUme = new Task("Ume", "Talk to Ume", House), Bring = new Task("Bring", "Bring the mugwort to Ume", House), ToTetsuzo = new Task("Tetsuzo", "Talk to Tetsuzo", Smithy),
            Ask = new Task("Sota", "Find Sota", "Ume is looking for him by the well"), Find = new Task("Sota", "Find Sota", "The clearing: out through the gate and back down the path"),
            Defeat = new Task("Jubei", "Defeat Jubei", "In the clearing"),
            Key = new Task("Free", "Free Sota", "Jubei carried the key"), Cage = new Task("Free", "Free Sota", "Open the cage on the cart"),
            UmeAfter = new Task("Ume after", "Go back to Ume", House), TetsuzoAfter = new Task("Tetsuzo after", "Talk to Tetsuzo", Smithy),
            Rest = new Task("Rest", "Rest for the night", "The empty cottage at the east end: sit down by the hearth");
        private static readonly Task[] Gather = MakeGather();

        private static Task[] MakeGather()
        {
            var all = new Task[BlackCloth.Mugwort];
            for (int i = 0; i < all.Length; i++) all[i] = new Task("Gather", $"Gather mugwort for Ume  {i}/{BlackCloth.Mugwort}", "At the edge of the trees, east beyond the field", $"Gather mugwort for Ume  {all.Length}/{all.Length}");
            return all;
        }

        /// <param name="into">Emptied and filled anew.</param>
        public static void Of(BlackCloth story, List<Task> into)
        {
            into.Clear();
            switch (story.Scene)
            {
                case Scene.Village:
                    if (story.Errand == Errand.None) into.Add(ToUme);
                    else if (story.Errand == Errand.Gathers) into.Add(Gather[story.Gathered]);
                    else if (story.Errand == Errand.Carries) into.Add(Bring);
                    else if (!story.HasTalkedWith("Tetsuzo")) into.Add(ToTetsuzo);
                    break;
                case Scene.BoyGone:
                    into.Add(story.HasTalkedWith("Ume") ? Find : Ask);
                    break;
                case Scene.Clearing:
                    into.Add(Defeat);
                    break;
                case Scene.Freeing:
                    into.Add(story.HasToken ? Cage : Key);
                    break;
                case Scene.After:
                    if (!story.HasTalkedWith("Ume")) into.Add(UmeAfter);
                    if (!story.HasTalkedWith("Tetsuzo")) into.Add(TetsuzoAfter);
                    if (into.Count == 0) into.Add(Rest);
                    break;
            }
        }
    }
}
