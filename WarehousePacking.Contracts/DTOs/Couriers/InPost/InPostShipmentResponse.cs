using System.Text.Json;
using System.Text.Json.Serialization;

namespace WarehousePacking.Contracts.DTOs.Couriers.InPost
{
    /// <summary>A ShipX shipment, as returned on create and by GET /v1/shipments/{id}.</summary>
    public class InPostShipmentResponse
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        /// <summary>created → offers_prepared → offer_selected → confirmed (label available) → ...</summary>
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("tracking_number")]
        public string? TrackingNumber { get; set; }

        [JsonPropertyName("offers")]
        public List<InPostOffer>? Offers { get; set; }

        [JsonPropertyName("transactions")]
        public List<InPostTransaction>? Transactions { get; set; }
    }

    public class InPostOffer
    {
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("unavailability_reasons")]
        public JsonElement? UnavailabilityReasons { get; set; }
    }

    /// <summary>The purchase of the selected offer; a failed one carries the error in <see cref="Details"/>.</summary>
    public class InPostTransaction
    {
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("details")]
        public InPostErrorResponse? Details { get; set; }
    }

    /// <summary>ShipX error body: {"status":400,"error":"validation_failed","description":"...","details":{...}}.</summary>
    public class InPostErrorResponse
    {
        [JsonPropertyName("status")]
        public int Status { get; set; }

        [JsonPropertyName("error")]
        public string? Error { get; set; }

        [JsonPropertyName("message")]
        public string? Message { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("details")]
        public JsonElement? Details { get; set; }
    }

    /// <summary>GET /v1/points?name=... — a collection even for a single name.</summary>
    public class InPostPointsResponse
    {
        [JsonPropertyName("items")]
        public List<InPostPoint> Items { get; set; } = new();
    }

    public class InPostPoint
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>"Operating" when the point accepts parcels.</summary>
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("functions")]
        public List<string>? Functions { get; set; }

        [JsonPropertyName("location_description")]
        public string? LocationDescription { get; set; }

        [JsonPropertyName("address")]
        public InPostPointAddress? Address { get; set; }
    }

    public class InPostPointAddress
    {
        [JsonPropertyName("line1")]
        public string? Line1 { get; set; }

        [JsonPropertyName("line2")]
        public string? Line2 { get; set; }
    }
}
