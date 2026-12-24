using WMMS.BLL.Model.GenericResponseApi;
using WMMS.Domain.Entities;

namespace WMMS.BLL.Services.Interface
{
	public interface IStockMovementService
	{
		Task<GenericResponseApi<bool>> MoveToMarket(StockTransfer stockTransfer, int quantity);
		Task<GenericResponseApi<bool>> ReturnToWareHouse(StockTransfer stockTransfer, int quantity);
	}
}
