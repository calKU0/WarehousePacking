namespace WarehousePacking.Contracts.DTOs
{
    /// <summary>
    /// The courier of this package may not be changed at all — not even with
    /// the manager password (kp.CanChangeCourier error 50002, e.g. Dropshipping).
    /// </summary>
    public class CourierChangeLockedException : InvalidOperationException
    {
        public CourierChangeLockedException(string message) : base(message) { }
    }
}
