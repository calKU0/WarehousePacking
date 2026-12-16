namespace WarehousePacking.Contracts.DTOs.Couriers.InPost
{
    /// <summary>
    /// What an InPost package must satisfy before it is sent. Shared by the
    /// packing screens, the shipping screen and the API, so the operator is
    /// stopped with the same reason everywhere and ShipX never sees a package
    /// it would refuse.
    /// </summary>
    public static class InPostParcelRules
    {
        /// <summary>Heaviest parcel InPost's courier service accepts (ShipX refuses anything above).</summary>
        public const decimal CourierMaxWeightKg = 50m;

        public static bool HasDimensions(PackageData package) =>
            package.Length > 0 && package.Width > 0 && package.Height > 0;

        /// <summary>The compartment the package's dimensions fit, or null when it fits none or has no dimensions.</summary>
        public static ParcelLockerFit? FitLocker(PackageData package) =>
            ParcelLockerSizeSpec.Fit(package.Length, package.Width, package.Height);

        /// <summary>Why the package cannot go with InPost yet; empty when it can.</summary>
        public static string Validate(PackageData package)
        {
            if (package.ShipmentServices.ParcelLocker)
            {
                // A locker parcel goes by the compartment the operator picked;
                // ShipX takes the class (template) and needs no dimensions.
                if (string.IsNullOrWhiteSpace(package.PickupPoint))
                    return "Podaj kod paczkomatu.";

                if (package.ParcelLockerSize is null)
                    return "Wybierz gabaryt skrytki paczkomatu (A, B lub C).";

                var largest = ParcelLockerSizeSpec.Largest;
                if (package.Weight > largest.MaxWeightKg)
                    return $"Paczka do paczkomatu może ważyć maks. {largest.MaxWeightKg} kg (jest {package.Weight:0.##} kg).";

                return string.Empty;
            }

            // A courier parcel is priced by its dimensions; ShipX refuses it without them.
            if (!HasDimensions(package))
                return "Podaj wymiary paczki (Aktualizuj wymiary).";

            if (package.Weight > CourierMaxWeightKg)
                return $"InPost Kurier przyjmuje paczki do {CourierMaxWeightKg} kg (jest {package.Weight:0.##} kg) — wybierz innego kuriera.";

            return string.Empty;
        }
    }
}
