using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Tutorial
{
    [Serializable]
    public struct TutorialPrompt
    {
        [SerializeField] private string actionId;
        [SerializeField] private string textKey;

        public string ActionId => actionId;
        public string TextKey => textKey;
    }
}
