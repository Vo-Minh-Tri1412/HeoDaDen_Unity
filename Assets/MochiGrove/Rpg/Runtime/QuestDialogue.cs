using UnityEngine;

namespace MochiGrove.Rpg.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/RPG/Quest Dialogue")]
    public sealed class QuestDialogue : ScriptableObject
    {
        [SerializeField] private string speaker;
        [SerializeField, TextArea] private string offer;
        [SerializeField, TextArea] private string missingItem;
        [SerializeField, TextArea] private string readyToDeliver;
        [SerializeField, TextArea] private string completed;
        [SerializeField] private string acceptLabel = "Nhận nhiệm vụ";
        [SerializeField] private string deliverLabel = "Giao vật phẩm";
        [SerializeField] private string leaveLabel = "Kết thúc";

        public string Speaker => speaker;
        public string Offer => offer;
        public string MissingItem => missingItem;
        public string ReadyToDeliver => readyToDeliver;
        public string Completed => completed;
        public string AcceptLabel => acceptLabel;
        public string DeliverLabel => deliverLabel;
        public string LeaveLabel => leaveLabel;

        public bool IsConfigured => !string.IsNullOrWhiteSpace(speaker) && !string.IsNullOrWhiteSpace(offer) &&
            !string.IsNullOrWhiteSpace(missingItem) && !string.IsNullOrWhiteSpace(readyToDeliver) &&
            !string.IsNullOrWhiteSpace(completed) && !string.IsNullOrWhiteSpace(acceptLabel) &&
            !string.IsNullOrWhiteSpace(deliverLabel) && !string.IsNullOrWhiteSpace(leaveLabel);
    }
}
