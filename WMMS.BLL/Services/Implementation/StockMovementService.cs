using WMMS.BLL.Model.GenericResponseApi;
using WMMS.BLL.Services.Interface;
using WMMS.Domain.Entities;
using WMMS.Domain.UnitOfWorkInterface;

namespace WMMS.BLL.Services.Implementation
{
	public class StockMovementService : IStockMovementService
	{
		private readonly IUnitOfWork unitOfWork;

		public StockMovementService(IUnitOfWork unitOfWork)
		{
			this.unitOfWork = unitOfWork;
		}

		public async Task<GenericResponseApi<bool>> MoveToMarket(StockTransfer stockTransfer, int quantity)
		{
			var response = new GenericResponseApi<bool>();

			var wareHouseInventory = await GetWareHouseInventory(stockTransfer);

			if (wareHouseInventory == null || !wareHouseInventory.HasEnough(quantity))
			{
				response.Failure("Not enough products in stock.", 404);
				return response;
			}

			var marketInventory = await GetMarketInventory(stockTransfer);

			if (marketInventory == null)
			{
				marketInventory = new MarketInventory
				{
					MarketId = stockTransfer.MarketId,
					ProductId = stockTransfer.ProductId,
					ProductName = stockTransfer.ProductName
				};

				await unitOfWork.GetRepository<MarketInventory>().AddAsync(marketInventory);
			}

			wareHouseInventory.Decrease(quantity);
			marketInventory.Increase(quantity);

			if (marketInventory.ArrivalDate < stockTransfer.TransferDate)
			{
				marketInventory.ArrivalDate = stockTransfer.TransferDate;
			}

			response.Success(true);
			return response;
		}

		public async Task<GenericResponseApi<bool>> ReturnToWareHouse(StockTransfer stockTransfer, int quantity)
		{
			var response = new GenericResponseApi<bool>();

			var wareHouseInventory = await GetWareHouseInventory(stockTransfer);

			if (wareHouseInventory == null)
			{
				response.Failure("Warehouse inventory not found.", 404);
				return response;
			}

			var marketInventory = await GetMarketInventory(stockTransfer);

			if (marketInventory == null || !marketInventory.HasEnough(quantity))
			{
				response.Failure("Not enough products in market to return.", 400);
				return response;
			}

			marketInventory.Decrease(quantity);
			wareHouseInventory.Increase(quantity);

			response.Success(true);
			return response;
		}

		private async Task<WareHouseInventory> GetWareHouseInventory(StockTransfer stockTransfer)
		{
			return await unitOfWork
				.GetRepository<WareHouseInventory>()
				.FirstOrDefaultAsync(x => x.ProductId == stockTransfer.ProductId && x.WareHouseId == stockTransfer.WareHouseId);
		}

		private async Task<MarketInventory> GetMarketInventory(StockTransfer stockTransfer)
		{
			return await unitOfWork
				.GetRepository<MarketInventory>()
				.FirstOrDefaultAsync(x => x.ProductId == stockTransfer.ProductId && x.MarketId == stockTransfer.MarketId);
		}
	}
}
