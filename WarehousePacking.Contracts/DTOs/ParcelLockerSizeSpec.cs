using WarehousePacking.Contracts.Data.Enums;

namespace WarehousePacking.Contracts.DTOs
{
    /// <summary>
    /// A parcel locker compartment of a given size class, as published by InPost.
    /// Axes follow ShipX: the class is decided by the height, while length and
    /// width are the same for every class.
    /// </summary>
    public sealed record ParcelLockerSizeSpec(ParcelLockerSize Size, int HeightCm, int LengthCm, int WidthCm, decimal MaxWeightKg)
    {
        /// <summary>"8 × 38 × 64 cm"</summary>
        public string Dimensions => $"{HeightCm} × {LengthCm} × {WidthCm} cm";

        /// <summary>Smallest first, so the first one a carton fits is its class.</summary>
        public static readonly IReadOnlyList<ParcelLockerSizeSpec> All = new[]
        {
            new ParcelLockerSizeSpec(ParcelLockerSize.A, 8, 38, 64, 25),
            new ParcelLockerSizeSpec(ParcelLockerSize.B, 19, 38, 64, 25),
            new ParcelLockerSizeSpec(ParcelLockerSize.C, 41, 38, 64, 25)
        };

        public static ParcelLockerSizeSpec Largest => All[^1];

        /// <summary>
        /// The smallest compartment the carton fits in, turned so it does: the
        /// operator measures length/width/height in whatever order, and the
        /// carton is laid in the compartment the way that fits. Null when it fits
        /// none, including the largest.
        /// </summary>
        public static ParcelLockerFit? Fit(int a, int b, int c)
        {
            if (a <= 0 || b <= 0 || c <= 0)
                return null;

            var orientations = new[]
            {
                (H: a, L: b, W: c), (H: a, L: c, W: b),
                (H: b, L: a, W: c), (H: b, L: c, W: a),
                (H: c, L: a, W: b), (H: c, L: b, W: a)
            };

            foreach (var spec in All)
            {
                // Lowest height first, so the carton lies as flat as it can.
                foreach (var o in orientations.OrderBy(o => o.H))
                {
                    if (o.H <= spec.HeightCm && o.L <= spec.LengthCm && o.W <= spec.WidthCm)
                        return new ParcelLockerFit(spec.Size, o.H, o.L, o.W);
                }
            }

            return null;
        }
    }

    /// <summary>The size class a carton fits, with its dimensions in that compartment's axes (cm).</summary>
    public sealed record ParcelLockerFit(ParcelLockerSize Size, int HeightCm, int LengthCm, int WidthCm);
}
