using AutoMapper;
using Microsoft.EntityFrameworkCore;
using WMMS.BLL.Model.DTO_s.StockTransferDTO_s;
using WMMS.BLL.Model.GenericResponseApi;
using WMMS.BLL.Services.Interface;
using WMMS.Domain.Entities;
using WMMS.Domain.Exceptions;
using WMMS.Domain.UnitOfWorkInterface;

namespace WMMS.BLL.Services.Implementation
{
	public class StockTransferService : IStockTransferService
	{
		private readonly IUnitOfWork unitOfWork;
		private readonly IMapper mapper;
		private readonly IStockMovementService stockMovementService;
		private readonly IOwnershipService ownershipService;

		public StockTransferService(IUnitOfWork unitOfWork, IMapper mapper, IStockMovementService stockMovementService, IOwnershipService ownershipService)
		{
			this.unitOfWork = unitOfWork;
			this.mapper = mapper;
			this.stockMovementService = stockMovementService;
			this.ownershipService = ownershipService;
		}

		public async Task<GenericResponseApi<bool>> CreateStockTransfer(CreateStockTransferDTO createStockTransfer)
		{
			var response = new GenericResponseApi<bool>();

			if (!await ownershipService.CanTransferToMarket(createStockTransfer.WareHouseId, createStockTransfer.MarketId))
			{
				response.Failure("Access denied", 403);
				return response;
			}

			if (createStockTransfer.Quantity <= 0)
			{
				response.Failure("Quantity must be greater than zero", 400);
				return response;
			}

			try
			{
				// StockTransfer obyekti yaratmaq
				var stockTransfer = mapper.Map<StockTransfer>(createStockTransfer);

				var movement = await stockMovementService.MoveToMarket(stockTransfer, stockTransfer.Quantity);

				if (!movement.IsSuccess)
				{
					return movement;
				}

				await unitOfWork.GetRepository<StockTransfer>().AddAsync(stockTransfer);

				// Dəyişiklikləri yaddaşa saxlamaq
				await unitOfWork.Commit();

				// Müvəffəqiyyətli cavab
				response.Success(true);
				return response;
			}
			catch (Exception ex) when (ex is not StockConflictException)
			{
				// Xəta baş verdikdə, müvafiq olaraq cavab qaytarırıq
				response.Failure($"An error occurred: {ex.Message}", 500);
				return response;
			}

		}

		public async Task<GenericResponseApi<List<List<GetWareHouseTransferDTO>>>> GetWareHouseTransfer(int wareHouseId)
		{
			var response = new GenericResponseApi<List<List<GetWareHouseTransferDTO>>>();

			if (!await ownershipService.CanAccessWareHouse(wareHouseId))
			{
				response.Failure("Access denied", 403);
				return response;
			}

			try
			{
				var transfers = await unitOfWork
					.GetRepository<StockTransfer>()
					.GetAsQueryable().Include(x => x.Product)
					.Where(x => x.WareHouseId == wareHouseId)
					.OrderBy(x => x.TransferDate)
					.ToListAsync();

				if (!transfers.Any())
				{
					response.Failure("No transfers found for this product in the specified warehouse.");
					return response;
				}

				var result = new List<List<GetWareHouseTransferDTO>>();
				foreach (var transfer in transfers)
				{
					var transferGroup = new List<GetWareHouseTransferDTO>
					{

					mapper.Map<GetWareHouseTransferDTO>(transfer)
					};

					result.Add(transferGroup);
				}

				response.Success(result);

			}
			catch (Exception ex)
			{
				response.Failure(ex.Message, 500);
			}
			return response;
		}

		public async Task<GenericResponseApi<List<List<GetMarketTransferDTO>>>> GetMarketTransfer(int marketId)
		{
			var response = new GenericResponseApi<List<List<GetMarketTransferDTO>>>();

			if (!await ownershipService.CanAccessMarket(marketId))
			{
				response.Failure("Access denied", 403);
				return response;
			}

			try
			{
				var transfers = await unitOfWork
					.GetRepository<StockTransfer>()
					.GetAsQueryable().Include(x => x.Product)
					.Where(x => x.MarketId == marketId)
					.OrderBy(x => x.TransferDate)
					.ToListAsync();

				if (!transfers.Any())
				{
					response.Failure("No transfers found for this product in the specified market.");
					return response;
				}

				var result = new List<List<GetMarketTransferDTO>>();
				foreach (var transfer in transfers)
				{
					var transferGroup = new List<GetMarketTransferDTO>
					{
					   mapper.Map<GetMarketTransferDTO>(transfer)
					};
					result.Add(transferGroup);
				}

				response.Success(result);
			}
			catch (Exception ex)
			{
				response.Failure(ex.Message, 500);
			}

			return response;
		}


		public async Task<GenericResponseApi<bool>> DeleteStockTransfer(int id)
		{
			var response = new GenericResponseApi<bool>();

			var stockTransfer = await unitOfWork.GetRepository<StockTransfer>().FirstOrDefaultAsync(x => x.Id == id);

			if (stockTransfer == null)
			{
				response.Failure("Transfer not found", 404);
				return response;
			}

			if (!await ownershipService.CanAccessWareHouse(stockTransfer.WareHouseId))
			{
				response.Failure("Access denied", 403);
				return response;
			}

			var movement = await stockMovementService.ReturnToWareHouse(stockTransfer, stockTransfer.Quantity);

			if (!movement.IsSuccess)
			{
				return movement;
			}

			unitOfWork.GetRepository<StockTransfer>().DeleteAsync(stockTransfer);

			await unitOfWork.Commit();
			response.Success(true);
			return response;
		}

		public async Task<GenericResponseApi<bool>> UpdateStockTransfer(UpdateStockTransfer updateStockTransfer)
		{
			var response = new GenericResponseApi<bool>();

			var stockTransfer = await unitOfWork.GetRepository<StockTransfer>().FirstOrDefaultAsync(x => x.Id == updateStockTransfer.Id);

			if (stockTransfer == null)
			{
				response.Failure("Transfer not found", 404);
				return response;
			}

			if (!await ownershipService.CanAccessWareHouse(stockTransfer.WareHouseId))
			{
				response.Failure("Access denied", 403);
				return response;
			}

			if (updateStockTransfer.Quantity <= 0)
			{
				response.Failure("Quantity must be greater than zero", 400);
				return response;
			}

			int difference = updateStockTransfer.Quantity - stockTransfer.Quantity;

			var mapping = mapper.Map(updateStockTransfer, stockTransfer);

			if (difference != 0)
			{
				var movement = difference > 0
					? await stockMovementService.MoveToMarket(mapping, difference)
					: await stockMovementService.ReturnToWareHouse(mapping, -difference);

				if (!movement.IsSuccess)
				{
					return movement;
				}
			}

			unitOfWork.GetRepository<StockTransfer>().UpdateAsync(mapping);

			await unitOfWork.Commit();
			response.Success(true);
			return response;
		}

	}
}
