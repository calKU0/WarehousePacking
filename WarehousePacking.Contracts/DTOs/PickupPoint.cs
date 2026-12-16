namespace WarehousePacking.Contracts.DTOs
{
    /// <summary>A parcel locker / pickup point as checked against the courier's points directory.</summary>
    public class PickupPoint
    {
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;

        /// <summary>The point exists, is operating and accepts parcels for collection.</summary>
        public bool IsValid { get; set; }

        /// <summary>Why the point cannot be used; empty when <see cref="IsValid"/>.</summary>
        public string ValidationMessage { get; set; } = string.Empty;
    }
}
