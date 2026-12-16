using WarehousePacking.Contracts.Data.Enums;

namespace WarehousePacking.Contracts.DTOs
{
    public class RoutesStatus
    {
        public bool DPDClosed { get; set; }
        public bool GLSClosed { get; set; }
        public bool FedexClosed { get; set; }
        public bool InPostClosed { get; set; }

        /// <summary>Whether today's route of this courier is already closed; false for couriers without a route.</summary>
        public bool IsClosed(Courier courier) => courier switch
        {
            Courier.DPD => DPDClosed,
            Courier.GLS => GLSClosed,
            Courier.Fedex => FedexClosed,
            Courier.InPost => InPostClosed,
            _ => false
        };

        public void MarkClosed(Courier courier)
        {
            switch (courier)
            {
                case Courier.DPD: DPDClosed = true; break;
                case Courier.GLS: GLSClosed = true; break;
                case Courier.Fedex: FedexClosed = true; break;
                case Courier.InPost: InPostClosed = true; break;
            }
        }
    }
}
