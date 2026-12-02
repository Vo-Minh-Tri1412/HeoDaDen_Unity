using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [Serializable]
    public struct BodySocket
    {
        [SerializeField] private string id, partId;
        [SerializeField] private string[] compatibleItemTags;

        public string Id => id;
        public string PartId => partId;
        public IReadOnlyList<string> CompatibleItemTags => compatibleItemTags;
    }
}
