namespace MochiGrove.Gameplay.Runtime.Food
{
    public readonly struct FoodRatePoint
    {
        public readonly double Celsius, Rate;
        public FoodRatePoint(double celsius, double rate) => (Celsius, Rate) = (celsius, rate);
    }
}
