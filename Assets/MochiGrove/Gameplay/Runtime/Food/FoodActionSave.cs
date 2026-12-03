namespace MochiGrove.Gameplay.Runtime.Food
{
    public readonly struct FoodActionSave
    {
        public readonly FoodRequest Request;
        public readonly FoodResult Result;
        public readonly FoodCommitted? Receipt;

        public FoodActionSave(in FoodRequest request, FoodResult result, FoodCommitted? receipt) =>
            (Request, Result, Receipt) = (request, result, receipt);
    }
}
