using WarehousePacking.Contracts.DTOs;

namespace WarehousePacking.Contracts.Services
{
    public interface IPickupPointService
    {
        /// <summary>
        /// Looks the point up in the courier's directory. Always answers with a
        /// point; one that does not exist comes back with <see cref="PickupPoint.IsValid"/> false.
        /// </summary>
        Task<PickupPoint> ValidateAsync(string code);
    }
}
