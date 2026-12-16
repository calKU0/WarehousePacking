using System.IO.Compression;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WarehousePacking.Contracts.Data.Enums;
using WarehousePacking.Contracts.DTOs;
using WarehousePacking.Contracts.DTOs.Couriers.InPost;
using WarehousePacking.Contracts.Settings;
using WarehousePacking.Infrastructure.Mapping;
using WarehousePacking.Infrastructure.Services.Couriers.Common;

namespace WarehousePacking.Infrastructure.Services.Couriers
{
    /// <summary>
    /// InPost ShipX API — courier deliveries and parcel lockers alike; the
    /// mapper picks the service from the package.
    ///
    /// ShipX creates shipments asynchronously: the create call only registers
    /// the shipment, then InPost prepares, selects and buys an offer in the
    /// background. The tracking number and the label exist only once the
    /// shipment is "confirmed", so creation polls for that.
    /// </summary>
    public sealed class InPostService : CourierServiceBase
    {
        private const string StatusConfirmed = "confirmed";
        private const string TransactionFailure = "failure";

        // ShipX prints at most this many shipments per handover document.
        private const int MaxShipmentsPerPrintout = 100;

        private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);

        private readonly HttpClient _httpClient;
        private readonly IParcelMapper<InPostShipmentRequest> _mapper;
        private readonly InPostSettings _settings;

        public InPostService(
            HttpClient httpClient,
            IParcelMapper<InPostShipmentRequest> mapper,
            IOptions<CourierSettings> options,
            ILogger<InPostService> logger)
            : base(logger)
        {
            _httpClient = httpClient;
            _mapper = mapper;
            _settings = options.Value.InPost;
        }

        protected override Courier Courier => Courier.InPost;

        private string OrganizationPath => $"v1/organizations/{_settings.OrganizationId}";

        protected override string GetTrackingLink(string trackingNumber) =>
            $"https://inpost.pl/sledzenie-przesylek?number={trackingNumber}";

        protected override async Task<CreatedShipment> CreateShipmentAsync(PackageData package)
        {
            InPostShipmentRequest request;
            try
            {
                request = _mapper.Map(package);
            }
            catch (ArgumentException ex)
            {
                throw CourierApiException.InvalidPackageData(ex.Message, ex);
            }

            var body = await SendAsync(HttpMethod.Post, $"{OrganizationPath}/shipments", request, "Błąd danych paczki InPost", rejectionIsInvalidPackageData: true);
            var created = CourierJson.TryDeserialize<InPostShipmentResponse>(body)
                ?? throw new CourierApiException("InPost nie zwrócił utworzonej przesyłki.");

            var confirmed = await WaitForConfirmationAsync(created.Id);
            var label = await GetLabelAsync(created.Id);

            return new CreatedShipment(confirmed.TrackingNumber!, label, ExternalId: created.Id.ToString());
        }

        /// <summary>
        /// ShipX withdraws a shipment only until its offer is bought, which by the
        /// time a label is printed it always is. Not fatal, like GLS: the ERP
        /// document still has to go, and an unused InPost label is never
        /// handed over.
        /// </summary>
        public override async Task CancelShipmentAsync(MinPackageData shipment)
        {
            if (!long.TryParse(shipment.ExternalId, out var shipmentId))
            {
                Logger.LogWarning("InPost shipment {TrackingNumber} has no ShipX id, nothing to cancel", shipment.TrackingNumber);
                return;
            }

            try
            {
                await SendAsync(HttpMethod.Delete, $"v1/shipments/{shipmentId}", payload: null, "Błąd InPost przy anulowaniu przesyłki", rejectionIsInvalidPackageData: false);
            }
            catch (CourierApiException ex)
            {
                Logger.LogWarning(ex, "InPost did not cancel shipment {ShipmentId} ({TrackingNumber})", shipmentId, shipment.TrackingNumber);
            }
        }

        /// <summary>Handover confirmation ("potwierdzenie nadania") for the route's shipments.</summary>
        protected override async Task<IReadOnlyList<string>> GenerateProtocolDocumentsAsync(IReadOnlyCollection<RoutePackages> packages)
        {
            var shipmentIds = packages
                .Select(p => long.TryParse(p.ExternalId, out var id) ? id : 0)
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            if (shipmentIds.Count == 0)
                throw new CourierApiException("Brak przesyłek InPost do wygenerowania protokołu.");

            var documents = new List<string>();
            foreach (var chunk in shipmentIds.Chunk(MaxShipmentsPerPrintout))
            {
                var query = string.Join("&", chunk.Select(id => $"shipment_ids[]={id}"));
                var file = await GetFileAsync($"{OrganizationPath}/dispatch_orders/printouts?{query}&format=Pdf", "Błąd InPost przy generowaniu protokołu");
                documents.AddRange(ExtractPdfs(file).Select(Convert.ToBase64String));
            }

            return documents;
        }

        private async Task<InPostShipmentResponse> WaitForConfirmationAsync(long shipmentId)
        {
            var deadline = DateTime.UtcNow.AddSeconds(Math.Max(_settings.ConfirmationTimeoutSeconds, 1));
            InPostShipmentResponse? shipment = null;

            while (DateTime.UtcNow < deadline)
            {
                await Task.Delay(PollInterval);

                var body = await SendAsync(HttpMethod.Get, $"v1/shipments/{shipmentId}", payload: null, "Błąd InPost przy sprawdzaniu przesyłki", rejectionIsInvalidPackageData: false);
                shipment = CourierJson.TryDeserialize<InPostShipmentResponse>(body);
                if (shipment is null)
                    continue;

                if (shipment.Status == StatusConfirmed && !string.IsNullOrWhiteSpace(shipment.TrackingNumber))
                    return shipment;

                var failure = shipment.Transactions?.LastOrDefault(t => t.Status == TransactionFailure);
                if (failure is not null)
                    throw new CourierApiException($"InPost nie przyjął płatności za przesyłkę {shipmentId}: {DescribeTransactionError(failure.Details)}");
            }

            throw new CourierApiException(
                $"InPost nie potwierdził przesyłki {shipmentId} w ciągu {_settings.ConfirmationTimeoutSeconds} s (status: {shipment?.Status ?? "nieznany"}).");
        }

        private async Task<string> GetLabelAsync(long shipmentId)
        {
            var label = await GetFileAsync($"v1/shipments/{shipmentId}/label?format=Zpl&type={_settings.LabelType}", "Błąd pobierania etykiety InPost");
            if (label.Length == 0)
                throw new CourierApiException("InPost nie zwrócił etykiety.");

            return Convert.ToBase64String(label);
        }

        /// <summary>
        /// Sends an authorised JSON request and returns the body, or throws with
        /// ShipX's error. A 400/422 on the shipment itself is InPost refusing
        /// the package's data, which is reported as invalid package data.
        /// </summary>
        private async Task<string> SendAsync(HttpMethod method, string path, object? payload, string errorPrefix, bool rejectionIsInvalidPackageData)
        {
            using var request = new HttpRequestMessage(method, path);
            if (payload is not null)
                request.Content = CourierJson.ToContent(payload);

            using var response = await _httpClient.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw Rejection(response.StatusCode, body, errorPrefix, rejectionIsInvalidPackageData);

            return body;
        }

        private async Task<byte[]> GetFileAsync(string path, string errorPrefix)
        {
            using var response = await _httpClient.GetAsync(path);

            if (!response.IsSuccessStatusCode)
                throw Rejection(response.StatusCode, await response.Content.ReadAsStringAsync(), errorPrefix, rejectionIsInvalidPackageData: false);

            return await response.Content.ReadAsByteArrayAsync();
        }

        private static CourierApiException Rejection(HttpStatusCode status, string body, string errorPrefix, bool rejectionIsInvalidPackageData)
        {
            var message = $"{errorPrefix} ({(int)status}): {DescribeError(body)}";
            var rejected = status is HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity;

            return rejectionIsInvalidPackageData && rejected
                ? CourierApiException.InvalidPackageData(message)
                : new CourierApiException(message);
        }

        /// <summary>One ZIP per service when the printout spans several; a plain PDF otherwise.</summary>
        private static IEnumerable<byte[]> ExtractPdfs(byte[] file)
        {
            var isZip = file.Length > 3 && file[0] == 'P' && file[1] == 'K';
            if (!isZip)
                return new[] { file };

            using var archive = new ZipArchive(new MemoryStream(file), ZipArchiveMode.Read);
            return archive.Entries
                .Where(e => e.Name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                .Select(e =>
                {
                    using var stream = e.Open();
                    using var copy = new MemoryStream();
                    stream.CopyTo(copy);
                    return copy.ToArray();
                })
                .ToList();
        }

        private static string DescribeError(string body)
        {
            var error = CourierJson.TryDeserialize<InPostErrorResponse>(body);
            return error is null ? body : Describe(error);
        }

        private static string DescribeTransactionError(InPostErrorResponse? error) => error?.Error switch
        {
            null => "nieznany błąd transakcji",
            "debt_collection" => "konto InPost jest zablokowane lub nie ma środków (debt_collection)",
            _ => Describe(error)
        };

        /// <summary>"validation_failed: opis (receiver.phone: invalid)".</summary>
        private static string Describe(InPostErrorResponse error)
        {
            var text = error.Error ?? string.Empty;

            var message = error.Description ?? error.Message;
            if (!string.IsNullOrWhiteSpace(message) && message != error.Error)
                text += $": {message}";

            var details = DescribeDetails(error.Details);
            if (details.Length > 0)
                text += $" ({details})";

            return text;
        }

        /// <summary>
        /// Flattens {"receiver":{"phone":["invalid"]}} into "receiver.phone: invalid".
        /// Some errors (label generation) put a plain sentence there instead.
        /// </summary>
        private static string DescribeDetails(JsonElement? details)
        {
            if (details is { ValueKind: JsonValueKind.String } text)
                return text.GetString() ?? string.Empty;

            if (details is not { ValueKind: JsonValueKind.Object } root)
                return string.Empty;

            var parts = new List<string>();
            Walk(root, string.Empty);
            return string.Join(", ", parts);

            void Walk(JsonElement element, string path)
            {
                switch (element.ValueKind)
                {
                    case JsonValueKind.Object:
                        foreach (var property in element.EnumerateObject())
                            Walk(property.Value, path.Length == 0 ? property.Name : $"{path}.{property.Name}");
                        break;
                    case JsonValueKind.Array:
                        var values = element.EnumerateArray()
                            .Where(v => v.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array))
                            .Select(v => v.ToString())
                            .ToList();
                        if (values.Count > 0)
                            parts.Add($"{path}: {string.Join("/", values)}");
                        foreach (var nested in element.EnumerateArray().Where(v => v.ValueKind is JsonValueKind.Object or JsonValueKind.Array))
                            Walk(nested, path);
                        break;
                    default:
                        parts.Add($"{path}: {element}");
                        break;
                }
            }
        }
    }
}
