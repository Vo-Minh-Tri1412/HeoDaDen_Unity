using UnityEngine;
namespace MochiGrove.TitanMission.Integration
{
    public sealed class MissionSite : MonoBehaviour
    {
        [SerializeField] private MissionSiteKind kind;
        [SerializeField] private string title;
        [SerializeField, TextArea] private string description;
        [SerializeField] private int eggSlot;
        public MissionSiteKind Kind => kind;
        public string Title => title;
        public string Description => description;
        public int EggSlot => eggSlot;
    }
}
