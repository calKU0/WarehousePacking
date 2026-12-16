namespace WarehousePacking.Server.Settings
{
    /// <summary>InPost Geowidget — the map the operator picks a parcel locker from.</summary>
    public class InPostSettings
    {
        /// <summary>
        /// Host serving inpost-geowidget.js/.css: https://geowidget.inpost.pl
        /// (sandbox: https://sandbox-easy-geowidget-sdk.easypack24.net).
        /// </summary>
        public string GeowidgetUrl { get; set; } = "https://geowidget.inpost.pl";

        /// <summary>Geowidget token generated in the InPost manager (API → Geowidget).</summary>
        public string GeowidgetToken { get; set; } = string.Empty;
    }
}
