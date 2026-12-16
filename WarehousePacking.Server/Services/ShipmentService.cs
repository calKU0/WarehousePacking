using System.Net;
using WarehousePacking.Contracts.Data.Enums;
using WarehousePacking.Contracts.DTOs;
using WarehousePacking.Contracts.DTOs.Requests;

namespace WarehousePacking.Server.Services
{
    public class ShipmentService
    {
        private readonly HttpClient _dbClient;

        public ShipmentService(IHttpClientFactory httpFactory, ClientContext clientContext)
        {
            _dbClient = httpFactory.CreateClient("Database");
            clientContext.Attach(_dbClient);
        }

        public async Task<PackageData?> GetShipmentDataByBarcode(string barcode)
        {
            // Escape the barcode: values like "%10..." are otherwise treated as
            // percent-encoding in the query string and decoded to control chars,
            // silently corrupting the code the API/DB receives.
            var response = await _dbClient.GetAsync($"api/shipments/shipment-data?barcode={Uri.EscapeDataString(barcode)}");

            if (response.IsSuccessStatusCode)
            {
                if (response.StatusCode == HttpStatusCode.NoContent || response.Content.Headers.ContentLength == 0)
                {
                    return null;
                }

                return await response.Content.ReadFromJsonAsync<PackageData?>();
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                var message = await response.Content.ReadAsStringAsync();
                throw new InvalidOperationException(message);
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var message = await response.Content.ReadAsStringAsync();
                throw new ArgumentException(message);
            }

            var generic = await response.Content.ReadAsStringAsync();
            throw new Exception(generic);
        }

        public async Task<List<Recipient>?> SearchAddress(string code)
        {
            var response = await _dbClient.GetAsync($"api/shipments/search-address?code={Uri.EscapeDataString(code)}");

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<List<Recipient>?>();
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                var message = await response.Content.ReadAsStringAsync();
                throw new InvalidOperationException(message);
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var message = await response.Content.ReadAsStringAsync();
                throw new ArgumentException(message);
            }

            var generic = await response.Content.ReadAsStringAsync();
            throw new Exception(generic);
        }

        public async Task<List<SearchInvoiceResult>?> SearchInvoice(string code)
        {
            var response = await _dbClient.GetAsync($"api/shipments/search-invoice?code={Uri.EscapeDataString(code)}");

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<List<SearchInvoiceResult>?>();
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                var message = await response.Content.ReadAsStringAsync();
                throw new InvalidOperationException(message);
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var message = await response.Content.ReadAsStringAsync();
                throw new ArgumentException(message);
            }

            var generic = await response.Content.ReadAsStringAsync();
            throw new Exception(generic);
        }

        public async Task<ShipmentResponse> SendPackage(PackageData package)
        {
            var response = await _dbClient.PostAsJsonAsync($"api/shipments/create-shipment", package);

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<ShipmentResponse>();
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                var message = await response.Content.ReadAsStringAsync();
                throw new InvalidOperationException(message);
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var message = await response.Content.ReadAsStringAsync();
                throw new ArgumentException(message);
            }

            var generic = await response.Content.ReadAsStringAsync();
            throw new Exception(generic);
        }

        /// <summary>Checks a parcel locker code against InPost; throws when InPost cannot be asked.</summary>
        public async Task<PickupPoint> ValidatePickupPoint(string code)
        {
            var response = await _dbClient.GetAsync($"api/shipments/pickup-point?code={Uri.EscapeDataString(code)}");

            if (response.IsSuccessStatusCode)
                return (await response.Content.ReadFromJsonAsync<PickupPoint>())!;

            throw new Exception(await response.Content.ReadAsStringAsync());
        }

        public async Task<bool> DeleteShipment(Courier courier, int wysNumber, int wysType)
        {
            var response = await _dbClient.DeleteAsync($"api/shipments/delete-shipment?courier={courier}&wysNumber={wysNumber}&wysType={wysType}");

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<bool>();
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var message = await response.Content.ReadAsStringAsync();
                throw new ArgumentException(message);
            }

            var generic = await response.Content.ReadAsStringAsync();
            throw new Exception(generic);
        }

        public async Task<RoutesStatus> GetRoutesStatus()
        {
            var response = await _dbClient.GetAsync($"api/shipments/routes-status");

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<RoutesStatus>();
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                var message = await response.Content.ReadAsStringAsync();
                throw new InvalidOperationException(message);
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var message = await response.Content.ReadAsStringAsync();
                throw new ArgumentException(message);
            }

            var generic = await response.Content.ReadAsStringAsync();
            throw new Exception(generic);
        }

        public async Task<List<RoutePackages>> GetRoutePackages(Courier courier)
        {
            var response = await _dbClient.GetAsync($"api/shipments/route-packages?courier={courier}");

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<List<RoutePackages>>();
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                var message = await response.Content.ReadAsStringAsync();
                throw new InvalidOperationException(message);
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var message = await response.Content.ReadAsStringAsync();
                throw new ArgumentException(message);
            }

            var generic = await response.Content.ReadAsStringAsync();
            throw new Exception(generic);
        }

        public async Task<CourierProtocolResponse> CloseRoute(Courier courier)
        {
            var response = await _dbClient.PostAsJsonAsync($"api/shipments/close-route", courier);

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<CourierProtocolResponse>();
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                var message = await response.Content.ReadAsStringAsync();
                throw new InvalidOperationException(message);
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var message = await response.Content.ReadAsStringAsync();
                throw new ArgumentException(message);
            }

            var generic = await response.Content.ReadAsStringAsync();
            throw new Exception(generic);
        }

        public async Task<bool> IsPackageReadyToShip(string barcode)
        {
            var response = await _dbClient.GetAsync($"api/shipments/is-package-ready-to-ship?barcode={Uri.EscapeDataString(barcode)}");

            if (response.IsSuccessStatusCode)
            {
                if (response.StatusCode == HttpStatusCode.NoContent || response.Content.Headers.ContentLength == 0)
                {
                    return false;
                }

                return await response.Content.ReadFromJsonAsync<bool>();
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                var message = await response.Content.ReadAsStringAsync();
                throw new InvalidOperationException(message);
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var message = await response.Content.ReadAsStringAsync();
                throw new ArgumentException(message);
            }

            var generic = await response.Content.ReadAsStringAsync();
            throw new Exception(generic);
        }
    }
}