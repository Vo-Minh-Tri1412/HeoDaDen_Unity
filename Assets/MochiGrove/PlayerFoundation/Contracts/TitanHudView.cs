namespace MochiGrove.PlayerFoundation.Contracts
{
    public readonly struct TitanHudView
    {
        public bool Visible { get; }
        public float Health { get; }
        public float MaxHealth { get; }
        public string Activity { get; }
        public float WindupFraction { get; }
        public bool PlayerInStrikeDanger { get; }
        public bool Recovering { get; }

        public TitanHudView(bool visible, float health, float maxHealth, string activity, float windupFraction, bool playerInStrikeDanger, bool recovering)
        {
            Visible = visible;
            Health = health;
            MaxHealth = maxHealth;
            Activity = activity;
            WindupFraction = windupFraction;
            PlayerInStrikeDanger = playerInStrikeDanger;
            Recovering = recovering;
        }
    }
}
