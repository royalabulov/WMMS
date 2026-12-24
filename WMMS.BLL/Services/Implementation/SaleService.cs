using AutoMapper;
using Microsoft.EntityFrameworkCore;
using WMMS.BLL.Model.DTO_s.SaleDTO_s;
using WMMS.BLL.Model.GenericResponseApi;
using WMMS.BLL.Services.Interface;
using WMMS.Domain.Entities;
using WMMS.Domain.UnitOfWorkInterface;

namespace WMMS.BLL.Services.Implementation
{
	public class SaleService : ISaleService
	{
		private readonly IUnitOfWork unitOfWork;
		private readonly IMapper mapper;
		private readonly IOwnershipService ownershipService;

		public SaleService(IUnitOfWork unitOfWork, IMapper mapper, IOwnershipService ownershipService)
		{
			this.unitOfWork = unitOfWork;
			this.mapper = mapper;
			this.ownershipService = ownershipService;
		}

		public async Task<GenericResponseApi<bool>> CreateSale(CreateSaleDTO createSaleDto)
		{
			var response = new GenericResponseApi<bool>();

			if (!await ownershipService.CanAccessMarket(createSaleDto.MarketId))
			{
				response.Failure("Access denied", 403);
				return response;
			}

			if (createSaleDto.Products.Count == 0)
			{
				response.Failure("A sale needs at least one product", 400);
				return response;
			}

			if (createSaleDto.SaleDate == default)
			{
				response.Failure("A sale needs a date", 400);
				return response;
			}

			var market = await unitOfWork.GetRepository<Market>().FirstOrDefaultAsync(x => x.Id == createSaleDto.MarketId);

			if (market == null)
			{
				response.Failure("Market not found", 404);
				return response;
			}

			foreach (var products in createSaleDto.Products)
			{
				if (products.Quantity <= 0)
				{
					response.Failure("Quantity must be greater than zero", 400);
					return response;
				}

				var product = await unitOfWork.GetRepository<Product>().FirstOrDefaultAsync(x => x.Id == products.ProductId);

				if (product == null)
				{
					response.Failure("Product with ID not found.", 404);
					return response;
				}

				if (product.IsExpiredOn(createSaleDto.SaleDate))
				{
					response.Failure($"{product.ProductName} is past its expiry date", 400);
					return response;
				}

				var marketInventory = await unitOfWork
					.GetRepository<MarketInventory>()
					.FirstOrDefaultAsync(x => x.MarketId == createSaleDto.MarketId && x.ProductId == products.ProductId);

				if (marketInventory == null || !marketInventory.HasEnough(products.Quantity))
				{
					response.Failure($"Not enough {product.ProductName} in stock", 400);
					return response;
				}

				var mapping = mapper.Map<Sale>(products);
				mapping.MarketId = createSaleDto.MarketId;
				mapping.TotalPrice = products.Quantity * marketInventory.GetSalePrice(product);
				mapping.SaleDate = createSaleDto.SaleDate;


				await unitOfWork.GetRepository<Sale>().AddAsync(mapping);

				marketInventory.Decrease(products.Quantity);
				unitOfWork.GetRepository<MarketInventory>().UpdateAsync(marketInventory);

			}
			await unitOfWork.Commit();
			response.Success(true);
			return response;
		}

		public async Task<GenericResponseApi<List<GetSaleSummaryResponseDTO>>> GetAllSale(int marketId, DateTime? startDate = null, DateTime? endDate = null)
		{
			var response = new GenericResponseApi<List<GetSaleSummaryResponseDTO>>();

			if (!await ownershipService.CanAccessMarket(marketId))
			{
				response.Failure("Access denied", 403);
				return response;
			}

			if (startDate == null)
			{
				startDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
			}

			if (endDate == null)
			{
				endDate = DateTime.Now;
			}

			var market = await unitOfWork.GetRepository<Market>().FirstOrDefaultAsync(x => x.Id == marketId);
			if (market == null)
			{
				response.Failure("Market not found", 404);
				return response;
			}

			var sales = await unitOfWork
				.GetRepository<Sale>()
				.GetAsQueryable()
				.Include(x => x.Product)
				.Where(x => x.MarketId == marketId && x.SaleDate.Date >= startDate.Value.Date && x.SaleDate.Date <= endDate.Value.Date)
				.ToListAsync();

			if (sales == null || !sales.Any())
			{
				response.Failure("No sales found for this date range", 404);
				return response;
			}

			var summarySales = sales.GroupBy(x => x.SaleDate.ToString("yyyy-MM"))
				.OrderBy(x => x.Key)
				.Select(x => new GetSaleSummaryResponseDTO
				{
					Month = x.Key,
					DailySales = x.GroupBy(x => new { x.SaleDate.Date, x.ProductId }).Select(x => new GetSaleDTO
					{
						SaleDate = x.Key.Date,
						ProductName = x.First().Product.ProductName,
						Quantity = x.Sum(x => x.Quantity),
						TotalPrice = x.Sum(x => x.TotalPrice)

					}).OrderBy(x => x.SaleDate).ThenBy(x => x.ProductName).ToList()

			}).ToList();


			foreach (var month in summarySales)
			{
				month.TotalQuantity = month.DailySales.Sum(s => s.Quantity);
				month.TotalPrice = month.DailySales.Sum(s => s.TotalPrice);
			}


			response.Success(summarySales);
			return response;
		}


	}
}
