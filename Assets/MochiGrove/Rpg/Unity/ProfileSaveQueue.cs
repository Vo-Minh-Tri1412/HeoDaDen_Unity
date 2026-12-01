using System;
using System.Threading.Tasks;
using MochiGrove.Rpg.Runtime;

namespace MochiGrove.Rpg.Unity
{
    // Called on the main thread. Only detached snapshots cross to the single I/O worker.
    public sealed class ProfileSaveQueue : IDisposable
    {
        private readonly IPlayerProfileStore store;
        private Task pending;
        private ProfileSnapshot writing, next;
        public Exception Error { get; private set; }
        public bool Busy => pending != null;
        public bool Dirty => pending != null || next != null;

        public ProfileSaveQueue(IPlayerProfileStore store) => this.store = store;

        public void Enqueue(ProfileSnapshot snapshot)
        {
            next = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
            StartWrite();
        }

        public void Poll()
        {
            if (pending == null || !pending.IsCompleted) return;
            try { pending.GetAwaiter().GetResult(); }
            catch (Exception ex) { Error = ex; next ??= writing; }
            pending = null;
            writing = null;
            StartWrite();
        }

        public void Retry()
        {
            Error = null;
            StartWrite();
        }

        public void Drain()
        {
            while (pending != null)
            {
                try { pending.GetAwaiter().GetResult(); } catch (Exception) { /* Poll records the error and retains the snapshot. */ }
                Poll();
            }
        }

        private void StartWrite()
        {
            if (pending != null || next == null || Error != null) return;
            var snapshot = next;
            writing = snapshot;
            next = null;
            pending = Task.Run(() => store.Save(snapshot));
        }

        public void Dispose() { Drain(); store.Dispose(); }
    }
}
