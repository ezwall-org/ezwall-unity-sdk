namespace EzwallSdk
{
    /// <summary>
    /// Optional launch settings for Quick launch mode.
    /// </summary>
    public sealed class EzwallOptions
    {
        public EzwallView View { get; set; }
        public string SubId1 { get; set; }
        public string SubId2 { get; set; }
        public string SubId3 { get; set; }

        public EzwallOptions(
            EzwallView view = EzwallView.All,
            string subId1 = null,
            string subId2 = null,
            string subId3 = null)
        {
            View = view;
            SubId1 = subId1;
            SubId2 = subId2;
            SubId3 = subId3;
        }
    }
}
