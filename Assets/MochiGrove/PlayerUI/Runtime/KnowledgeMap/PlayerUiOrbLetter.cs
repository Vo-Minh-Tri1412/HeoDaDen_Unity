using UnityEngine;

namespace MochiGrove.PlayerUI
{
    /// <summary>Payload disclosed to the player after a matching incoming delivery.</summary>
    internal sealed class PlayerUiOrbLetter
    {
        internal string TitleKey { get; }
        internal string BodyKey { get; }
        internal Texture Image { get; }

        internal PlayerUiOrbLetter(string titleKey, string bodyKey, Texture image = null) =>
            (TitleKey, BodyKey, Image) = (titleKey, bodyKey, image);
    }
}
