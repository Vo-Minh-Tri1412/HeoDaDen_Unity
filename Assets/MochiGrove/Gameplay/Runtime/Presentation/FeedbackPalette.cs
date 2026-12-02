using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Presentation
{
    internal static class FeedbackPalette
    {
        internal static Color Element(string id) => id switch
        {
            "ice" => new Color32(100, 216, 255, 255),
            "fire" => new Color32(255, 116, 61, 255),
            "shadow" or "darkness" => new Color32(154, 123, 255, 255),
            "earth" => new Color32(201, 149, 82, 255),
            "wind" => new Color32(102, 224, 168, 255),
            "light" => new Color32(255, 224, 125, 255),
            "water" => new Color32(59, 158, 255, 255),
            _ => new Color32(245, 242, 235, 255)
        };
    }
}
