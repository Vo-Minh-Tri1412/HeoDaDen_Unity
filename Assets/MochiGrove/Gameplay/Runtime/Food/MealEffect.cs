namespace MochiGrove.Gameplay.Runtime.Food
{
    public readonly struct MealEffect
    {
        public readonly float Satiety, Warmth, Health;
        public MealEffect(float satiety, float warmth, float health) =>
            (Satiety, Warmth, Health) = (satiety, warmth, health);
    }
}
