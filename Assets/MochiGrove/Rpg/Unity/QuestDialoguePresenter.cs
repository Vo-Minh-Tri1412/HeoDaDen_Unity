using MochiGrove.Rpg.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.Rpg.Unity
{
    public sealed class QuestDialoguePresenter : MonoBehaviour
    {
        [SerializeField] private Text speaker, title, line, actionLabel, leaveLabel;
        [SerializeField] private Button action;
        private PlayerProfile profile;
        private NpcQuestGiver giver;

        private void Awake() => action.onClick.AddListener(Advance);
        private void OnDestroy() { if (action) action.onClick.RemoveListener(Advance); }
        private void OnDisable() => Unsubscribe();

        public void Open(PlayerProfile player, NpcQuestGiver npc)
        {
            Unsubscribe();
            profile = player;
            giver = npc;
            gameObject.SetActive(true);
            profile.Changed += Refresh;
            Refresh();
        }

        public void Close()
        {
            Unsubscribe();
            gameObject.SetActive(false);
        }

        public void Advance()
        {
            if (!giver || profile == null || !action.gameObject.activeSelf) return;
            var quest = giver.Quest;
            if (profile.GetQuestState(quest.Id) == QuestState.NotStarted)
                profile.TryAccept(quest);
            else
                profile.TryDeliver(quest);
            Refresh();
        }

        private void Unsubscribe()
        {
            if (profile != null) profile.Changed -= Refresh;
            profile = null;
            giver = null;
        }

        private void Refresh()
        {
            if (!giver || profile == null) return;
            var quest = giver.Quest;
            var dialogue = giver.Dialogue;
            speaker.text = dialogue.Speaker;
            title.text = quest.Title;
            leaveLabel.text = dialogue.LeaveLabel;
            switch (profile.GetQuestState(quest.Id))
            {
                case QuestState.NotStarted:
                    Show(dialogue.Offer, dialogue.AcceptLabel);
                    break;
                case QuestState.Active:
                    bool ready = profile.HasItems(quest.RequiredItem.Id, quest.Quantity);
                    Show(ready ? dialogue.ReadyToDeliver : dialogue.MissingItem, ready ? dialogue.DeliverLabel : null);
                    break;
                case QuestState.Completed:
                    Show(dialogue.Completed, null);
                    break;
            }
        }

        private void Show(string text, string choice)
        {
            line.text = text;
            actionLabel.text = choice == null ? string.Empty : choice + "  ·  E";
            action.gameObject.SetActive(choice != null);
        }
    }
}
