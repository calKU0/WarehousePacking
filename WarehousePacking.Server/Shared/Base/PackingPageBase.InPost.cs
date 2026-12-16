using WarehousePacking.Contracts.Data.Enums;
using WarehousePacking.Contracts.DTOs;
using WarehousePacking.Contracts.DTOs.Couriers.InPost;
using WarehousePacking.Server.Helpers;
using WarehousePacking.Server.Shared.Components.Modals;

namespace WarehousePacking.Server.Shared.Base
{
    /// <summary>
    /// InPost. A locker parcel goes by the compartment (A/B/C) the operator
    /// picks for the carton; a courier parcel is measured before its label, as
    /// the courier prices by size and refuses a parcel without dimensions.
    /// Locker packing also starts with a notice of the limits.
    /// </summary>
    public partial class PackingPageBase
    {
        protected ParcelLockerSizeModal ParcelLockerSizeModal = new();
        protected ParcelLockerConsentModal ParcelLockerConsentModal = new();

        protected bool IsParcelLockerPacking =>
            CourierHelper.IsParcelLocker(CurrentJl.Courier, CurrentJl.CourierName, CurrentJl.ShipmentServices);

        /// <summary>
        /// InPost courier, while the package is still open: the dimensions are saved
        /// when it is closed — the same form Schenker and Hellmann get on the bottom level.
        /// </summary>
        protected bool RequiresPackageDimensions =>
            CurrentJl.Courier == Courier.InPost && !IsParcelLockerPacking && !CurrentJl.PackageClosed;

        /// <summary>
        /// Moving a locker parcel to another courier delivers it to the address
        /// instead, so the client has to agree first. True when nothing needs asking.
        /// </summary>
        protected async Task<bool> IsLeavingParcelLockerAgreedAsync(Courier courier) =>
            !IsParcelLockerPacking || courier == Courier.InPost || await ParcelLockerConsentModal.ShowAsync();

        private decimal PackedWeight => PackedItems.Sum(i => i.ItemWeight * i.JlQuantity);

        /// <summary>Blocking notice with the locker limits, shown before the first item is packed.</summary>
        protected async Task ShowParcelLockerNoticeAsync()
        {
            if (!IsParcelLockerPacking)
                return;

            var largest = ParcelLockerSizeSpec.Largest;
            var sizes = string.Join("", ParcelLockerSizeSpec.All.Select(s =>
                $"<li><b>Gabaryt {s.Size}</b>: {s.Dimensions}</li>"));

            await Toast.ShowBlockingAsync(
                "Paczkomat InPost",
                $"Paczka trafi do paczkomatu — karton musi zmieścić się w skrytce (maks. <b>{largest.Dimensions}</b>, <b>{largest.MaxWeightKg} kg</b>):"
                + $"<ul class=\"text-start mt-2 mb-0\">{sizes}</ul>",
                ToastType.Warning);
        }

        /// <summary>
        /// The compartment the operator picked for the carton, or null when they
        /// backed out or the carton is too heavy for a locker (says so).
        /// </summary>
        protected async Task<ParcelLockerSize?> AskParcelLockerSizeAsync()
        {
            var largest = ParcelLockerSizeSpec.Largest;
            if (PackedWeight > largest.MaxWeightKg)
            {
                Toast.Show("Paczkomat", $"Paczka do paczkomatu może ważyć maks. {largest.MaxWeightKg} kg (spakowano {PackedWeight:0.##} kg) — etykieta nie została nadana.", ToastType.Warning);
                return null;
            }

            return await ParcelLockerSizeModal.ShowAsync(string.Empty);
        }

        /// <summary>
        /// The carton's dimensions for an InPost courier parcel, or null when the
        /// operator backed out or the carton cannot go — too heavy for InPost or a
        /// dimension left at 0. Says why in each case.
        /// </summary>
        protected async Task<Dimensions?> AskPackageDimensionsAsync()
        {
            if (PackedWeight > InPostParcelRules.CourierMaxWeightKg)
            {
                Toast.Show("InPost", $"Paczka kurierem InPost może ważyć maks. {InPostParcelRules.CourierMaxWeightKg} kg (spakowano {PackedWeight:0.##} kg) — etykieta nie została nadana.", ToastType.Warning);
                return null;
            }

            var dimensions = await DimensionsModal.Show();
            if (dimensions is null)
                return null;

            if (dimensions.Length <= 0 || dimensions.Width <= 0 || dimensions.Height <= 0)
            {
                Toast.Show("Wymiary paczki", "InPost wymaga wszystkich trzech wymiarów paczki — etykieta nie została nadana.", ToastType.Warning);
                return null;
            }

            return dimensions;
        }

        /// <summary>
        /// Last check of an InPost package before its label: everything ShipX
        /// needs is there. False after telling the operator what is missing.
        /// </summary>
        protected bool CanSendInPostPackage(PackageData package)
        {
            if (package.Courier != Courier.InPost)
                return true;

            if (package.ShipmentServices.ParcelLocker && string.IsNullOrWhiteSpace(package.PickupPoint))
            {
                Toast.Show(
                    "Brak paczkomatu",
                    "Na fakturze / WZ nie ma atrybutu <b>InPost punkt odbioru</b>.<br/>"
                    + "Nadaj numer wewnętrzny i wyślij paczkę z modułu Wysyłka paczek, wybierając paczkomat.",
                    ToastType.Warning);
                return false;
            }

            var invalid = InPostParcelRules.Validate(package);
            if (invalid.Length == 0)
                return true;

            Toast.Show("InPost", invalid, ToastType.Warning);
            return false;
        }
    }
}
