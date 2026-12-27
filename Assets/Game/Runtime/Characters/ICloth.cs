namespace Game
{
    /// <summary>Clothes that move by themselves.</summary>
    public interface ICloth
    {
        /// <summary>Keeps moving when no camera looks: for filming.</summary>
        bool NeverRests { get; set; }

        /// <summary>Lets the cloth come to rest on the body as it stands now.</summary>
        void Settle();
    }
}
