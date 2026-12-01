using System;
using UnityEngine;

namespace MochiGrove.Rpg.Runtime
{
    [Serializable]
    public struct QuestProgress
    {
        [SerializeField] private string questId;
        [SerializeField] private QuestState state;

        public string QuestId => questId;
        public QuestState State => state;

        public QuestProgress(string questId, QuestState state)
        {
            this.questId = questId;
            this.state = state;
        }
    }
}
