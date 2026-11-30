namespace EzwallSdk
{
    /// <summary>
    /// Lifecycle callbacks delivered on the Unity main thread.
    /// </summary>
    public interface IEzwallListener
    {
        void OnOpened();
        void OnClosed();
        void OnError(EzwallError error);
    }
}
