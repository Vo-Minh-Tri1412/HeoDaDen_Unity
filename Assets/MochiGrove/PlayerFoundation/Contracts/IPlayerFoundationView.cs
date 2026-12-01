namespace MochiGrove.PlayerFoundation.Contracts
{
    public interface IPlayerFoundationView
    {
        void Bind(IPlayerFoundation session);
        void Unbind();
    }
}
