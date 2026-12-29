using System.Collections.Generic;

namespace Game.Core
{
    public enum Skilled { Has, MayLearn, Unknown }
    /// <summary>The scroll has parts, one after the other.</summary>
    public enum ScrollPart { Sword, Bow, Hunt, Bare }

    /// <summary>
    /// What Ren can do, and what he may still learn, as it is painted on the scroll. What he can is painted; what somebody could show him is a pale beginning; of the rest nobody knows yet.
    /// Learned from people and by deeds, never bought with points.
    /// </summary>
    public sealed class Skill
    {
        private Skill(ScrollPart part, string picture, string name, string words, Skilled state) => (Part, Picture, Name, Words, State) = (part, picture, name, words, state);

        public ScrollPart Part { get; }
        /// <summary>What its picture is called; null for a blot.</summary>
        public string Picture { get; }
        public string Name { get; }
        public string Words { get; }
        public Skilled State { get; }

        public static string Called(ScrollPart part) => part switch { ScrollPart.Sword => "Of the sword", ScrollPart.Bow => "Of the bow", ScrollPart.Hunt => "Of the hunt", _ => "Left bare" };

        private static Skill Blot(string words) => new Skill(ScrollPart.Bare, null, "?", words, Skilled.Unknown);

        public static readonly IReadOnlyList<Skill> All = new[]
        {
            new Skill(ScrollPart.Sword, "cut", "The flowing cut", "A cut begins where the last one ended. The hand never goes back for it.", Skilled.Has),
            new Skill(ScrollPart.Sword, "thrust", "The thrust", "One hand, one step, the whole arm behind the point.", Skilled.Has),
            new Skill(ScrollPart.Sword, "guard", "The guard", "The blade lies across the cut, never along it.", Skilled.Has),
            new Skill(ScrollPart.Sword, "kick", "The kick", "The master did not teach this one. The road did.", Skilled.Has),
            new Skill(ScrollPart.Sword, "charge", "The burning cut", "Kept back until the steel itself grows hot. The brush stopped in the middle of the stroke.", Skilled.MayLearn),
            new Skill(ScrollPart.Sword, "turn", "The turning cut", "One stroke for all who stand around. Only the feet are painted.", Skilled.MayLearn),
            new Skill(ScrollPart.Bow, "bow", "The held breath", "Draw, and wait until the wood is silent. Somebody who hunts could show it.", Skilled.MayLearn),
            new Skill(ScrollPart.Hunt, "hunter", "The hunter's knife", "Fur, meat and fang, and nothing spoiled. Somebody who hunts could show it.", Skilled.MayLearn),
            Blot("The paper is bare here."),
            Blot("Something was painted here, and washed off again."),
            Blot("The brush was set down, and taken up again."),
            Blot("The master never came so far, or never told anybody.")
        };
    }
}
