using System.Collections.Generic;
using MochiGrove.PlayerFoundation.Contracts;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    public interface IFoundationAvatarBridge
    {
        Texture Preview { get; }
        void Bind(Transform modelRoot, IReadOnlyDictionary<string, FoundationItem> items);
        void Apply(IReadOnlyList<EquipmentView> equipped);
        void SetPreviewOpen(bool open);
        void Rotate(float degrees);
        void Zoom(float scale);
        void ResetView();
        void Unbind();
    }
}
