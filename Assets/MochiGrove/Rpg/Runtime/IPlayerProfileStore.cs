using System;

namespace MochiGrove.Rpg.Runtime
{
    public interface IPlayerProfileStore : IDisposable
    {
        ProfileSnapshot Load();
        void Save(ProfileSnapshot snapshot);
    }
}
