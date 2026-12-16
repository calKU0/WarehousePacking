using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using WarehousePacking.Contracts.Data.Enums;
using WarehousePacking.Contracts.DTOs;
using WarehousePacking.Contracts.DTOs.Couriers.InPost;
using WarehousePacking.Contracts.Settings;

namespace WarehousePacking.Infrastructure.Mapping
{
    /// <summary>
    /// Maps a package onto a ShipX shipment: a locker parcel (target point and
    /// the compartment template the operator picked) for the "Paczkomat" service, an
    /// address delivery with dimensions and weight otherwise. The sender is left out —
    /// ShipX fills in the organisation's own address.
    /// </summary>
    public sealed partial class InPostParcelMapper : IParcelMapper<InPostShipmentRequest>
    {
        public const string LockerService = "inpost_locker_standard";
        public const string CourierService = "inpost_courier_standard";

        // ShipX rejects references and comments longer than this.
        private const int MaxTextLength = 100;

        private readonly InPostSettings _settings;

        public InPostParcelMapper(IOptions<CourierSettings> options)
        {
            _settings = options?.Value?.InPost ?? throw new ArgumentNullException(nameof(options));
        }

        public InPostShipmentRequest Map(PackageData package)
        {
            ArgumentNullException.ThrowIfNull(package);

            var invalid = InPostParcelRules.Validate(package);
            if (invalid.Length > 0)
                throw new ArgumentException(invalid);

            var services = package.ShipmentServices;
            var request = new InPostShipmentRequest
            {
                Receiver = MapReceiver(package),
                Reference = Truncate(package.References),
                Comments = Truncate(package.Description),
                CustomAttributes = new InPostCustomAttributes { SendingMethod = _settings.SendingMethod }
            };
            var weight = new InPostWeight { Amount = Math.Round(Math.Max(package.Weight, 0.1m), 2) };

            if (services.ParcelLocker)
            {
                // The compartment the operator picked; ShipX sizes the parcel from the template.
                request.Service = LockerService;
                request.CustomAttributes.TargetPoint = package.PickupPoint.Trim().ToUpperInvariant();
                request.Parcels.Add(new InPostParcel { Template = Template(package.ParcelLockerSize!.Value), Weight = weight });
            }
            else
            {
                request.Service = CourierServiceFor(services);
                request.Receiver.Address = MapAddress(package.Recipient);
                request.Parcels.Add(new InPostParcel { Dimensions = Millimetres(package.Length, package.Width, package.Height), Weight = weight });
                request.AdditionalServices = CourierAdditionalServices(services);
            }

            if (services.COD && services.CODAmount > 0)
            {
                request.Cod = new InPostMoney { Amount = services.CODAmount };
                // InPost insists the cover is at least the amount collected.
                request.Insurance = new InPostMoney { Amount = Math.Max(services.CODAmount, package.Insurance) };
            }

            return request;
        }

        /// <summary>ShipX names the locker compartments small / medium / large.</summary>
        internal static string Template(ParcelLockerSize size) => size switch
        {
            ParcelLockerSize.A => "small",
            ParcelLockerSize.B => "medium",
            ParcelLockerSize.C => "large",
            _ => throw new ArgumentOutOfRangeException(nameof(size), size, "Nieznany gabaryt paczkomatu.")
        };

        /// <summary>ShipX takes millimetres; packages are measured in centimetres.</summary>
        private static InPostDimensions Millimetres(int lengthCm, int widthCm, int heightCm) => new()
        {
            Length = lengthCm * 10,
            Width = widthCm * 10,
            Height = heightCm * 10
        };

        private static string CourierServiceFor(ShipmentServices services) => services switch
        {
            { D10: true } => "inpost_courier_express_1000",
            { D12: true } => "inpost_courier_express_1200",
            _ => CourierService
        };

        private static List<string>? CourierAdditionalServices(ShipmentServices services)
        {
            var additional = new List<string>();
            if (services.Saturday) additional.Add("saturday");
            if (services.ROD) additional.Add("rod");
            return additional.Count > 0 ? additional : null;
        }

        private static InPostPeer MapReceiver(PackageData package) => new()
        {
            Name = package.Recipient.Name.Trim(),
            CompanyName = package.Recipient.Name.Trim(),
            Email = FirstEmail(package.Recipient.Email),
            Phone = NormalizePhone(package.Recipient.Phone)
        };

        private static InPostAddress MapAddress(Recipient recipient)
        {
            var (street, building) = SplitStreet(recipient.Street, recipient.HomeNo);

            return new InPostAddress
            {
                Street = street,
                BuildingNumber = building,
                City = recipient.City.Trim(),
                PostCode = NormalizePostCode(recipient.PostalCode),
                CountryCode = string.IsNullOrWhiteSpace(recipient.Country) ? "PL" : recipient.Country.Trim()
            };
        }

        /// <summary>
        /// The ERP keeps "Długa 12/3" in one field (sometimes with the number
        /// repeated in HomeNo); ShipX wants the street and the number apart.
        /// </summary>
        internal static (string Street, string Building) SplitStreet(string street, string homeNo)
        {
            street = street.Trim();
            homeNo = homeNo?.Trim() ?? string.Empty;

            if (homeNo.Length > 0 && street.EndsWith(homeNo, StringComparison.OrdinalIgnoreCase))
                return (street[..^homeNo.Length].Trim(), homeNo);

            var match = TrailingBuildingNumber().Match(street);
            if (match.Success)
                return (street[..match.Index].Trim(), match.Groups["number"].Value);

            return (street, homeNo);
        }

        /// <summary>ShipX validates Polish mobile numbers as 9 digits, without the country prefix.</summary>
        internal static string? NormalizePhone(string phone)
        {
            var digits = new string((phone ?? string.Empty).Where(char.IsDigit).ToArray());
            if (digits.Length == 11 && digits.StartsWith("48"))
                digits = digits[2..];
            if (digits.Length == 13 && digits.StartsWith("0048"))
                digits = digits[4..];

            return digits.Length == 0 ? null : digits;
        }

        private static string NormalizePostCode(string postalCode)
        {
            var digits = new string(postalCode.Where(char.IsDigit).ToArray());
            return digits.Length == 5 ? $"{digits[..2]}-{digits[2..]}" : postalCode.Trim();
        }

        private static string? FirstEmail(string email) =>
            (email ?? string.Empty)
                .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(e => e.Trim())
                .FirstOrDefault(e => e.Length > 0);

        private static string? Truncate(string text)
        {
            text = text?.Trim() ?? string.Empty;
            if (text.Length < 3)
                return null; // ShipX wants at least three characters or nothing.

            return text.Length <= MaxTextLength ? text : text[..MaxTextLength];
        }

        // "Długa 12", "Długa 12a", "Długa 12/3", "Długa 12 m. 3"
        [GeneratedRegex(@"\s(?<number>\d+[a-zA-Z]?(\s*[/\\]\s*\d+[a-zA-Z]?|\s+m\.?\s*\d+)?)$")]
        private static partial Regex TrailingBuildingNumber();
    }
}
