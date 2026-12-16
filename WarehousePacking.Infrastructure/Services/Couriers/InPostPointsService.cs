using Microsoft.Extensions.Logging;
using WarehousePacking.Contracts.DTOs;
using WarehousePacking.Contracts.DTOs.Couriers.InPost;
using WarehousePacking.Contracts.Services;
using WarehousePacking.Infrastructure.Services.Couriers.Common;

namespace WarehousePacking.Infrastructure.Services.Couriers
{
    /// <summary>Checks parcel locker codes against InPost's Points API.</summary>
    public sealed class InPostPointsService : IPickupPointService
    {
        private const string StatusOperating = "Operating";
        private const string FunctionParcelCollect = "parcel_collect";

        private readonly HttpClient _httpClient;
        private readonly ILogger<InPostPointsService> _logger;

        public InPostPointsService(HttpClient httpClient, ILogger<InPostPointsService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<PickupPoint> ValidateAsync(string code)
        {
            var name = code?.Trim().ToUpperInvariant() ?? string.Empty;
            if (name.Length == 0)
                return Invalid(name, "Podaj kod paczkomatu.");

            // A collection even for one name: an unknown point is simply an empty list.
            using var response = await _httpClient.GetAsync($"v1/points?name={Uri.EscapeDataString(name)}");
            var body = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("InPost Points API answered {Status} for point {Point}: {Body}", (int)response.StatusCode, name, body);
                throw new CourierApiException($"Nie udało się sprawdzić paczkomatu {name} w InPost ({(int)response.StatusCode}).");
            }

            var point = CourierJson.TryDeserialize<InPostPointsResponse>(body)?.Items
                .FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));

            if (point is null)
                return Invalid(name, $"Paczkomat {name} nie istnieje.");

            var result = new PickupPoint
            {
                Name = point.Name,
                Status = point.Status,
                Address = string.Join(", ", new[] { point.Address?.Line1, point.Address?.Line2 }.Where(l => !string.IsNullOrWhiteSpace(l))),
                Description = point.LocationDescription ?? string.Empty
            };

            if (!string.Equals(point.Status, StatusOperating, StringComparison.OrdinalIgnoreCase))
                result.ValidationMessage = $"Paczkomat {point.Name} jest nieaktywny (status: {point.Status}).";
            else if (point.Functions is not null && !point.Functions.Contains(FunctionParcelCollect))
                result.ValidationMessage = $"Paczkomat {point.Name} nie przyjmuje paczek do odbioru.";

            result.IsValid = result.ValidationMessage.Length == 0;
            return result;
        }

        private static PickupPoint Invalid(string name, string message) => new()
        {
            Name = name,
            IsValid = false,
            ValidationMessage = message
        };
    }
}
