namespace _Project._Scripts.Items
{
    public sealed class ShieldItem : Item
    {
        protected override bool ApplyTo(IItemCollector collector) =>
            collector.GetCapability<IShieldReceiver>()?.TryGrantShield() == true;
    }
}
