namespace WarehousePacking.Contracts.Settings
{
    public class InPostSettings
    {
        /// <summary>ShipX API, e.g. https://api-shipx-pl.easypack24.net (sandbox: https://sandbox-api-shipx-pl.easypack24.net).</summary>
        public string BaseUrl { get; set; } = string.Empty;

        /// <summary>Points API, e.g. https://api.inpost.pl (sandbox: https://sandbox-api-gateway-pl.easypack24.net).</summary>
        public string PointsBaseUrl { get; set; } = string.Empty;

        /// <summary>ShipX token; also authorises the Points API.</summary>
        public string Token { get; set; } = string.Empty;

        public int OrganizationId { get; set; }

        /// <summary>How parcels reach InPost: "dispatch_order" (courier picks them up) or e.g. "parcel_locker".</summary>
        public string SendingMethod { get; set; } = "dispatch_order";

        /// <summary>
        /// Label type for the ZPL label. ShipX renders Zebra labels only as "A6"
        /// (4x6" at 203 dpi) or "dpi203"/"dpi300"/"dpi600"; "normal" is refused.
        /// </summary>
        public string LabelType { get; set; } = "A6";

        /// <summary>
        /// ShipX buys the offer asynchronously after the shipment is created;
        /// this is how long to wait for the tracking number.
        /// </summary>
        public int ConfirmationTimeoutSeconds { get; set; } = 30;
    }
}
