namespace MochiGrove.Agents.Runtime
{
    public interface IWildlifeBehaviour
    {
        void Step(in WildlifeReadings readings, WildlifeProfile profile, long tick);
    }
}
