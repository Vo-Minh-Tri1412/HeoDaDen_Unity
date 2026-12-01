using MochiGrove.Rpg.Runtime;
using UnityEngine;

namespace MochiGrove.Rpg.Unity
{
    [DisallowMultipleComponent]
    public sealed class NpcQuestGiver : MonoBehaviour
    {
        [SerializeField] private DeliveryQuest quest;
        [SerializeField] private QuestDialogue dialogue;
        [SerializeField] private Transform conversationPoint;

        public DeliveryQuest Quest => quest;
        public QuestDialogue Dialogue => dialogue;
        public Transform ConversationPoint => conversationPoint;
    }
}
