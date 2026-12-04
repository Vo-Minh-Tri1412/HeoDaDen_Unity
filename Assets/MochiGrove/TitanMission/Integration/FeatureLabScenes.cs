namespace MochiGrove.TitanMission.Integration
{
    public static class FeatureLabScenes
    {
        public const string Folder = "Assets/MochiGrove/TitanMission/Content/Labs";
        public static readonly string[] Names =
        {
            "Melee", "NPC Reactions", "Fire and Heat", "Tabby", "Stealth", "Magic", "Environment Rules"
        };

        public static string Path(int index) => $"{Folder}/L{index + 1} {Names[index]}.unity";
    }
}

