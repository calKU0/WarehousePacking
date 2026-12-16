using System.ComponentModel;

namespace WarehousePacking.Contracts.Data.Enums
{
    /// <summary>
    /// InPost parcel locker size class ("klasa gabarytu"). The names match the
    /// values of the ERP shipment attribute, so they round-trip through it as text.
    /// </summary>
    public enum ParcelLockerSize
    {
        [Description("Gabaryt A")]
        A,

        [Description("Gabaryt B")]
        B,

        [Description("Gabaryt C")]
        C
    }
}
