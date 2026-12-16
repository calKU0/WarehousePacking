using WarehousePacking.Contracts.Data.Enums;
using WarehousePacking.Contracts.DTOs;

namespace WarehousePacking.Server.Helpers
{
    public static class CourierHelper
    {

        private static string imageVersion = "v=2";

        public static readonly Courier[] AllowedCouriersForLabel =
        {
            Courier.GLS,
            Courier.DPD,
            Courier.DPD_Romania,
            Courier.Fedex,
            Courier.InPost
        };

        private static readonly Dictionary<string, Courier> CourierMapping = new()
        {
            ["fedex"] = Courier.Fedex,
            ["dpd-romania"] = Courier.DPD_Romania,
            ["dpd"] = Courier.DPD,
            ["gls"] = Courier.GLS,
            ["odbiór własny"] = Courier.Personal_Collection,
            ["hellmann"] = Courier.Hellmann,
            ["transport na zlecenie"] = Courier.Transport_On_Request,
            ["trans. na zlecenie"] = Courier.Transport_On_Request,
            ["transport odbiorcy"] = Courier.Recipient_Transport,
            ["transport dostawcy"] = Courier.Supplier_Transport,
            ["raben"] = Courier.Raben,
            ["schenker"] = Courier.Schenker,
            ["suus"] = Courier.Suus,
            ["dachser"] = Courier.Dachser,
            ["diera"] = Courier.Diera,
            ["inpost"] = Courier.InPost,
            ["kuehne"] = Courier.Kuehne_Nagel
        };

        /// <summary>
        /// InPost to a parcel locker. Packing screens get the service either as a
        /// flag or only through the delivery method's name, so both are checked.
        /// </summary>
        public static bool IsParcelLocker(Courier courier, string? courierName, ShipmentServices? services) =>
            courier == Courier.InPost
            && (services?.ParcelLocker == true || (courierName ?? string.Empty).Contains("paczkomat", StringComparison.OrdinalIgnoreCase));

        public static Courier GetCourierFromName(string name)
        {
            var lower = name.ToLower();
            foreach (var kvp in CourierMapping)
            {
                if (lower.Contains(kvp.Key))
                    return kvp.Value;
            }
            return Courier.Unknown;
        }

        public static string GetCourierLogo(ShipmentServices? shipmentServices, Courier? courier)
        {
            if (courier is null || courier == Courier.Unknown)
                return string.Empty;

            string courierName = LogoFileName(courier.GetDescription());
            var suffixes = new List<string>();

            if (shipmentServices != null)
            {
                foreach (var prop in typeof(ShipmentServices).GetProperties())
                {
                    if (prop.PropertyType == typeof(bool) && (bool)prop.GetValue(shipmentServices)!)
                    {
                        suffixes.Add(prop.Name);
                    }
                }
            }

            string basePath = "images/couriers/";
            string wwwRoot = Path.Combine(Environment.CurrentDirectory, "wwwroot");

            // Most specific first: a logo for the exact combination of services,
            // then one for any single service (a parcel locker shipment with COD
            // is still a parcel locker), then the plain courier logo.
            var candidates = suffixes.Count > 0
                ? suffixes.Prepend(string.Join(", ", suffixes)).Distinct()
                : Enumerable.Empty<string>();

            foreach (var suffix in candidates)
            {
                string pathWithSuffix = TryGetImagePath(basePath, $"{courierName}-{suffix}", wwwRoot);

                if (!string.IsNullOrEmpty(pathWithSuffix))
                    return pathWithSuffix;
            }

            return TryGetImagePath(basePath, courierName, wwwRoot);
        }

        /// <summary>
        /// Resolves a logo from a raw courier name. Tries the name as a logo
        /// file directly first (covers carriers whose stored name already matches
        /// a file, e.g. "Raben", "Suus"), then falls back to the fuzzy
        /// name-to-enum match. Returns empty when nothing fits.
        /// </summary>
        public static string GetCourierLogoByName(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return string.Empty;

            string wwwRoot = Path.Combine(Environment.CurrentDirectory, "wwwroot");
            var direct = TryGetImagePath("images/couriers/", LogoFileName(name), wwwRoot);
            if (!string.IsNullOrEmpty(direct))
                return direct;

            return GetCourierLogo(null, GetCourierFromName(name));
        }

        /// <summary>
        /// Logo file name for a courier name. IIS refuses URLs containing "+"
        /// (double escaping), so "Kuehne + Nagel" becomes "Kuehne Nagel".
        /// </summary>
        private static string LogoFileName(string name) =>
            string.Join(' ', name.Replace(":", "").Replace("+", " ").Split(' ', StringSplitOptions.RemoveEmptyEntries));

        private static string TryGetImagePath(string basePath, string fileName, string wwwRoot)
        {
            string[] extensions = { ".png", ".jpg", ".svg" };

            foreach (var ext in extensions)
            {
                string cleanRelativePath = $"{basePath}{fileName}{ext}";

                string physicalPath = Path.Combine(wwwRoot, cleanRelativePath.Replace("/", Path.DirectorySeparatorChar.ToString()));

                if (File.Exists(physicalPath))
                {
                    return $"{cleanRelativePath}?{imageVersion}";
                }
            }

            return string.Empty;
        }
    }
}