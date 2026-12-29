using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>One thing Ren has to do, and where. Two with the same name are the same task a step further on.</summary>
    public sealed class Task
    {
        /// <param name="at">The place on the map (StoryPlace).</param>
        public Task(string name, string words, string where, string at, string done = null) => (Name, Words, Where, At, Done) = (name, words, where, at, done ?? words);

        public string Name { get; }
        public string Words { get; }
        /// <summary>The words when it is done and struck through.</summary>
        public string Done { get; }
        /// <summary>A smaller line below.</summary>
        public string Where { get; }
        /// <summary>The place where it is done, as the story calls it.</summary>
        public string At { get; }
    }

    /// <summary>What there is to do now in the first chapter: at most two things, nothing where the way is plain or the story plays by itself.</summary>
    public static class Tasks
    {
        private const string House = "The big farmhouse, east of the well", Smithy = "The smithy, west of the well";

        private static readonly Task
            ToUme = new Task("Ume", "Talk to Ume", House, "Farmhouse"), Bring = new Task("Bring", "Bring the mugwort to Ume", House, "Farmhouse"), ToTetsuzo = new Task("Tetsuzo", "Talk to Tetsuzo", Smithy, "Forge"),
            Ask = new Task("Sota", "Find Sota", "Ume is looking for him by the well", "Square"), Follow = new Task("Sota", "Find Sota", "The clearing: out through the gate and back down the path", "EmptyClearing"),
            Track = new Task("Sota", "Find Sota", "Follow the wheel tracks west, into the woods", "Camp"),
            Defeat = new Task("Jubei", "Defeat Jubei", "In his camp", "Camp"),
            Key = new Task("Free", "Free Sota", "Jubei carried the key", "Camp"), Cage = new Task("Free", "Free Sota", "Open the cage on the cart", "Camp"),
            UmeAfter = new Task("Ume after", "Go back to Ume", House, "Farmhouse"), TetsuzoAfter = new Task("Tetsuzo after", "Talk to Tetsuzo", Smithy, "Forge"),
            Rest = new Task("Rest", "Rest for the night", "The empty cottage at the east end: sit down by the hearth", "Bed"),
            North = new Task("Fort", "Go to the old fort", "The road north, past the last cottage in the west", "RoadNorth"), Road = new Task("Fort", "Go to the old fort", "Follow the high road through the cedars", "TollGate"),
            Pay = new Task("Toll", "Get past the toll gate", "They want sixty mon", "TollGate"), Beyond = new Task("Fort", "Go to the old fort", "Follow the high road through the cedars", "Fort"),
            Horse = new Task("Horse", "See to the lame horse", "In Jubei's camp, west of the clearing", "Camp");
        private static readonly Task[] Gather = MakeGather();

        private static Task[] MakeGather()
        {
            var all = new Task[BlackCloth.Mugwort];
            for (int i = 0; i < all.Length; i++) all[i] = new Task("Gather", $"Gather mugwort for Ume  {i}/{BlackCloth.Mugwort}", "The glade in the woods: past the field, along the path east", "Glade", $"Gather mugwort for Ume  {all.Length}/{all.Length}");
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
                    into.Add(!story.HasTalkedWith("Ume") ? Ask : story.OnTheTrack ? Track : Follow);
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
                case Scene.Morning:
                    if (!story.HorseIsSound && !story.OnTheRoad) into.Add(Horse);
                    if (story.Passed == Passage.None && story.TollTold) into.Add(Pay);
                    into.Add(!story.OnTheRoad ? North : story.Passed != Passage.None ? Beyond : Road);
                    break;
            }
        }
    }
}
