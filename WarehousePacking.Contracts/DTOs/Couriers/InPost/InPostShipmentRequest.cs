using System.Text.Json.Serialization;

namespace WarehousePacking.Contracts.DTOs.Couriers.InPost
{
    /// <summary>POST /v1/organizations/{id}/shipments. The sender defaults to the organisation's own address.</summary>
    public class InPostShipmentRequest
    {
        [JsonPropertyName("receiver")]
        public InPostPeer Receiver { get; set; } = new();

        [JsonPropertyName("parcels")]
        public List<InPostParcel> Parcels { get; set; } = new();

        [JsonPropertyName("custom_attributes")]
        public InPostCustomAttributes? CustomAttributes { get; set; }

        [JsonPropertyName("cod")]
        public InPostMoney? Cod { get; set; }

        [JsonPropertyName("insurance")]
        public InPostMoney? Insurance { get; set; }

        [JsonPropertyName("service")]
        public string Service { get; set; } = string.Empty;

        [JsonPropertyName("additional_services")]
        public List<string>? AdditionalServices { get; set; }

        [JsonPropertyName("reference")]
        public string? Reference { get; set; }

        [JsonPropertyName("comments")]
        public string? Comments { get; set; }
    }

    public class InPostPeer
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("company_name")]
        public string? CompanyName { get; set; }

        [JsonPropertyName("first_name")]
        public string? FirstName { get; set; }

        [JsonPropertyName("last_name")]
        public string? LastName { get; set; }

        [JsonPropertyName("email")]
        public string? Email { get; set; }

        [JsonPropertyName("phone")]
        public string? Phone { get; set; }

        [JsonPropertyName("address")]
        public InPostAddress? Address { get; set; }
    }

    public class InPostAddress
    {
        [JsonPropertyName("street")]
        public string? Street { get; set; }

        [JsonPropertyName("building_number")]
        public string? BuildingNumber { get; set; }

        [JsonPropertyName("city")]
        public string? City { get; set; }

        [JsonPropertyName("post_code")]
        public string? PostCode { get; set; }

        [JsonPropertyName("country_code")]
        public string? CountryCode { get; set; }
    }

    /// <summary>A locker parcel names a template; a courier parcel gives its dimensions and weight.</summary>
    public class InPostParcel
    {
        [JsonPropertyName("template")]
        public string? Template { get; set; }

        [JsonPropertyName("dimensions")]
        public InPostDimensions? Dimensions { get; set; }

        [JsonPropertyName("weight")]
        public InPostWeight? Weight { get; set; }
    }

    public class InPostDimensions
    {
        [JsonPropertyName("length")]
        public decimal Length { get; set; }

        [JsonPropertyName("width")]
        public decimal Width { get; set; }

        [JsonPropertyName("height")]
        public decimal Height { get; set; }

        [JsonPropertyName("unit")]
        public string Unit { get; set; } = "mm";
    }

    public class InPostWeight
    {
        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }

        [JsonPropertyName("unit")]
        public string Unit { get; set; } = "kg";
    }

    public class InPostCustomAttributes
    {
        [JsonPropertyName("target_point")]
        public string? TargetPoint { get; set; }

        [JsonPropertyName("sending_method")]
        public string? SendingMethod { get; set; }
    }

    public class InPostMoney
    {
        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }

        [JsonPropertyName("currency")]
        public string Currency { get; set; } = "PLN";
    }
}
