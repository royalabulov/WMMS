using AutoMapper;
using Microsoft.EntityFrameworkCore;
using WMMS.BLL.Model.DTO_s.MarketInventoryDTO_s;
using WMMS.BLL.Model.GenericResponseApi;
using WMMS.BLL.Services.Interface;
using WMMS.Domain.Entities;
using WMMS.Domain.UnitOfWorkInterface;

namespace WMMS.BLL.Services.Implementation
{
	public class MarketInventoryService : IMarketInventoryService
	{
		private readonly IUnitOfWork unitOfWork;
		private readonly IMapper mapper;
		private readonly IOwnershipService ownershipService;

		public MarketInventoryService(IUnitOfWork unitOfWork, IMapper mapper, IOwnershipService ownershipService)
		{
			this.unitOfWork = unitOfWork;
			this.mapper = mapper;
			this.ownershipService = ownershipService;
		}

		public async Task<GenericResponseApi<List<GetAllMarketProductDTO>>> AllMarketProduct(int marketId)
		{
			var response = new GenericResponseApi<List<GetAllMarketProductDTO>>();

			if (!await ownershipService.CanAccessMarket(marketId))
			{
				response.Failure("Access denied", 403);
				return response;
			}

			var allProducts = await unitOfWork
				.GetRepository<MarketInventory>()
				.GetAsQueryable().Include(x => x.Product)
				.Where(x => x.MarketId == marketId)
				.ToListAsync();

			var mapping = mapper.Map<List<GetAllMarketProductDTO>>(allProducts);
			response.Success(mapping);
			return response;

		}

		public async Task<GenericResponseApi<bool>> DeleteProduct(int productId, int marketId)
		{
			var response = new GenericResponseApi<bool>();

			if (!await ownershipService.CanAccessMarket(marketId))
			{
				response.Failure("Access denied", 403);
				return response;
			}

			var getProductId = await unitOfWork
				.GetRepository<MarketInventory>()
				.FirstOrDefaultAsync(x => x.ProductId == productId && x.MarketId == marketId);

			if (getProductId == null)
			{
				response.Failure("Product not found", 404);
				return response;
			}
			unitOfWork.GetRepository<MarketInventory>().DeleteAsync(getProductId);
			await unitOfWork.Commit();
			response.Success(true);
			return response;
		}

		public async Task<GenericResponseApi<bool>> UpdateMarketProduct(UpdateMarketProductDTO updateMarketProductDTO)
		{
			var response = new GenericResponseApi<bool>();

			if (!await ownershipService.CanAccessMarket(updateMarketProductDTO.MarketId))
			{
				response.Failure("Access denied", 403);
				return response;
			}

			if (updateMarketProductDTO.ProductQuantity < 0)
			{
				response.Failure("Quantity cannot be negative", 400);
				return response;
			}

			if (updateMarketProductDTO.ProductPrice < 0)
			{
				response.Failure("Price cannot be negative", 400);
				return response;
			}

			var getProductId = await unitOfWork
				.GetRepository<MarketInventory>()
				.FirstOrDefaultAsync(x => x.MarketId == updateMarketProductDTO.MarketId && x.ProductId == updateMarketProductDTO.ProductId);

			if (getProductId == null)
			{
				response.Failure("Product not found", 404);
				return response;
			}

			var mapping = mapper.Map(updateMarketProductDTO, getProductId);

			var product = await unitOfWork.GetRepository<Product>().FirstOrDefaultAsync(x => x.Id == mapping.ProductId);

			// The stock list shows the catalogue price when the market has none.
			// Saving it as the market's own price would stop it following the catalogue.
			if (mapping.ProductPrice == product.Price)
			{
				mapping.ProductPrice = 0;
			}

			unitOfWork.GetRepository<MarketInventory>().UpdateAsync(mapping);
			await unitOfWork.Commit();
			response.Success(true);
			return response;
		}
	}
}
