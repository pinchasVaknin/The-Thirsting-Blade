namespace Game.Core
{
    /// <summary>How a line of a conversation is filmed.</summary>
    public enum Shot { Both, OverShoulder, Close }

    /// <summary>
    /// Chooses the picture for every line of a conversation: first the two of them, then whoever speaks, over the shoulder of the other. Nearer when somebody goes on speaking,
    /// and nearest where words come hard ("...").
    /// </summary>
    public sealed class Staging
    {
        private string _speaker;
        private Shot _shot;

        public Shot Next(Line line)
        {
            bool goesOn = _speaker == line.Who, first = _speaker == null;
            _speaker = line.Who;
            if (first) return _shot = Shot.Both;
            if (line.Words.StartsWith("...", System.StringComparison.Ordinal)) return _shot = Shot.Close;
            return _shot = goesOn && _shot == Shot.OverShoulder ? Shot.Close : Shot.OverShoulder;
        }
    }
}
