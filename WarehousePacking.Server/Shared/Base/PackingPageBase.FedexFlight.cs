using WarehousePacking.Contracts.Data.Enums;
using WarehousePacking.Server.Helpers;

namespace WarehousePacking.Server.Shared.Base
{
    /// <summary>
    /// FedEx by plane (Express flight) takes only rectangular cartons of a few
    /// allowed sizes; packing starts with a notice of the rules.
    /// </summary>
    public partial class PackingPageBase
    {
        private static readonly string[] FedexFlightCartons = { "60 × 60 × 40 cm", "90 × 30 × 10 cm", "70 × 35 × 60 cm", "80 × 50 × 40 cm" };

        protected bool IsFedexFlightPacking =>
            CurrentJl.Courier == Courier.Fedex && CurrentJl.ShipmentServices?.ByPlane == true;

        /// <summary>Blocking notice with the FedEx flight packing rules, shown before the first item is packed.</summary>
        protected async Task ShowFedexFlightNoticeAsync()
        {
            if (!IsFedexFlightPacking)
                return;

            var cartons = string.Join("", FedexFlightCartons.Select(c => $"<li>{c}</li>"));

            await Toast.ShowBlockingAsync(
                "FedEx Express – przesyłka lotnicza",
                "Pakuj w formie <b>prostopadłościanu</b>.<br/>"
                + "<b>1× najdłuższy bok + 2× wysokość + 2× szerokość &lt; 266 cm</b>.<br/>"
                + "Dopuszczalne opakowania kartonowe:"
                + $"<ul class=\"text-start mt-2 mb-0\">{cartons}</ul>",
                ToastType.Warning);
        }
    }
}
