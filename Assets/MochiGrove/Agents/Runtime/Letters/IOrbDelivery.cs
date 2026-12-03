namespace MochiGrove.Agents.Runtime.Letters
{
    /// <summary>Information owns admissions and receipt identity. A retry keeps the logical message and payload.</summary>
    public interface IOrbDelivery
    {
        LetterWriteResult Queue(OrbPayload payload, long tick);
        bool TryGetReceipt(in OrbMessageRef message, out OrbReceipt receipt);
    }
}
