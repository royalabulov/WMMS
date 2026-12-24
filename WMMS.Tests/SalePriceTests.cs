using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using WMMS.BLL.Model.DTO_s.MarketInventoryDTO_s;
using WMMS.BLL.Model.DTO_s.SaleDTO_s;
using WMMS.BLL.Model.GenericResponseApi;
using WMMS.Domain.Entities;
using Xunit;

namespace WMMS.Tests
{
	// The product costs 2 in the catalogue. A market may set its own price.
	public class SalePriceTests : IAsyncLifetime
	{
		private const decimal CataloguePrice = 2;

		private readonly SqlServerApiFactory factory = new();
		private HttpClient client = null!;
		private int productId;
		private int marketId;

		[Fact]
		public async Task SaleUsesTheMarketPrice()
		{
			await AssertStatus(HttpStatusCode.OK, SetMarketPrice(3.5m));

			await Sell(4);

			Assert.Equal(14, await ReportedTotal());
		}

		[Fact]
		public async Task SaleUsesTheCataloguePriceWhenTheMarketHasNone()
		{
			await Sell(4);

			Assert.Equal(4 * CataloguePrice, await ReportedTotal());
		}

		[Fact]
		public async Task PriceChangeKeepsEarlierSales()
		{
			await Sell(1);
			await AssertStatus(HttpStatusCode.OK, SetMarketPrice(5));
			await Sell(1);

			Assert.Equal(CataloguePrice + 5, await ReportedTotal());
		}

		[Fact]
		public async Task MarketListShowsThePriceUsedForSales()
		{
			Assert.Equal(CataloguePrice, await ListedPrice());

			await AssertStatus(HttpStatusCode.OK, SetMarketPrice(3.5m));

			Assert.Equal(3.5m, await ListedPrice());
		}

		[Fact]
		public async Task StockUpdateWithTheListedPriceKeepsFollowingTheCatalogue()
		{
			await AssertStatus(HttpStatusCode.OK, SetMarketPrice(await ListedPrice()));

			using (var context = factory.CreateContext())
			{
				(await context.Products.SingleAsync()).Price = 3;
				await context.SaveChangesAsync();
			}

			Assert.Equal(3, await ListedPrice());
			await Sell(1);
			Assert.Equal(3, await ReportedTotal());
		}

		[Fact]
		public async Task NegativeMarketPriceIsRejected()
		{
			await AssertStatus(HttpStatusCode.BadRequest, SetMarketPrice(-1));

			Assert.Equal(CataloguePrice, await ListedPrice());
		}

		[Fact]
		public async Task NegativeCataloguePriceIsRejected()
		{
			var product = new { id = productId, productName = "Milk", price = -1, createDate = DateTime.Now, expireDate = DateTime.Now.AddDays(7) };

			await AssertStatus(HttpStatusCode.BadRequest, client.PostAsJsonAsync("/api/Product/CreateProduct", product));
			await AssertStatus(HttpStatusCode.BadRequest, client.PutAsJsonAsync("/api/Product/UpdateProduct", product));

			using var context = factory.CreateContext();
			Assert.Equal(CataloguePrice, (await context.Products.SingleAsync()).Price);
		}

		// The market gets its stock through a transfer, as it does in real use.
		public async Task InitializeAsync()
		{
			client = await factory.CreateSignedInClient();

			using var context = factory.CreateContext();
			var admin = await context.Users.SingleAsync();
			var product = new Product { ProductName = "Milk", Price = CataloguePrice, CreateDate = DateTime.Now, ExpireDate = DateTime.Now.AddDays(7) };
			var wareHouse = new WareHouse { Name = "Main", Location = "Baku", ContactNumber = "000", AppUserId = admin.Id };
			var market = new Market { Name = "Center", Location = "Baku", AppUserId = admin.Id, WareHouse = wareHouse };
			context.AddRange(product, market, new WareHouseInventory { WareHouse = wareHouse, Product = product, WareHouseQuantity = 10 });
			await context.SaveChangesAsync();

			productId = product.Id;
			marketId = market.Id;

			await AssertStatus(HttpStatusCode.OK, client.PostAsJsonAsync("/api/StockTransfer/CreateStockTransfer", new
			{
				wareHouseId = wareHouse.Id,
				marketId,
				productId,
				productName = "Milk",
				quantity = 10,
				transferDate = DateTime.Now
			}));
		}

		public async Task DisposeAsync()
		{
			await factory.DisposeAsync();
		}

		private Task<HttpResponseMessage> SetMarketPrice(decimal productPrice)
		{
			return client.PutAsJsonAsync("/api/MarketInventory/UpdateMarketProduct", new
			{
				marketId,
				productId,
				productName = "Milk",
				productQuantity = 10,
				productPrice,
				arrivalDate = DateTime.Now
			});
		}

		private Task Sell(int quantity)
		{
			return AssertStatus(HttpStatusCode.OK, client.PostAsJsonAsync("/api/Sale/CreateSale", new
			{
				marketId,
				saleDate = DateTime.Now,
				products = new[] { new { productId, productName = "Milk", quantity } }
			}));
		}

		private async Task<decimal> ReportedTotal()
		{
			var report = await client.GetFromJsonAsync<GenericResponseApi<List<GetSaleSummaryResponseDTO>>>($"/api/Sale/GetAllSale?marketId={marketId}");
			return report!.Data.Sum(x => x.TotalPrice);
		}

		private async Task<decimal> ListedPrice()
		{
			var list = await client.GetFromJsonAsync<GenericResponseApi<List<GetAllMarketProductDTO>>>($"/api/MarketInventory/AllMarketProduct?marketId={marketId}");
			return Assert.Single(list!.Data).ProductPrice;
		}

		private static async Task AssertStatus(HttpStatusCode expected, Task<HttpResponseMessage> request)
		{
			Assert.Equal(expected, (await request).StatusCode);
		}
	}
}
