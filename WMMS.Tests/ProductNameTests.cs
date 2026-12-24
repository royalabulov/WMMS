using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using WMMS.BLL.Model.DTO_s.MarketInventoryDTO_s;
using WMMS.BLL.Model.GenericResponseApi;
using WMMS.Domain.Entities;
using Xunit;

namespace WMMS.Tests
{
	// Requests identify a product by its ID. The name always comes from the catalogue.
	public class ProductNameTests : IAsyncLifetime
	{
		private readonly SqlServerApiFactory factory = new();
		private HttpClient client = null!;
		private int productId;
		private int wareHouseId;
		private int marketId;

		[Fact]
		public async Task StockRequestsWorkWithoutAProductName()
		{
			await AssertStatus(HttpStatusCode.OK, client.PostAsJsonAsync("/api/WareHouseInventory/CreateWareHouseProduct", new
			{
				wareHouseId,
				productId,
				productQuantity = 10,
				arrivalDate = DateTime.Now
			}));
			await AssertStatus(HttpStatusCode.OK, client.PutAsJsonAsync("/api/WareHouseInventory/UpdateWareHouseProduct", new
			{
				wareHouseId,
				productId,
				wareHouseQuantity = 20,
				arrivalDate = DateTime.Now
			}));
		}

		[Fact]
		public async Task TransferRequestsWorkWithoutAProductName()
		{
			await AddStock();

			await AssertStatus(HttpStatusCode.OK, client.PostAsJsonAsync("/api/StockTransfer/CreateStockTransfer", new
			{
				wareHouseId,
				marketId,
				productId,
				quantity = 5,
				transferDate = DateTime.Now
			}));

			using var context = factory.CreateContext();
			var id = await context.Set<StockTransfer>().Select(x => x.Id).SingleAsync();

			await AssertStatus(HttpStatusCode.OK, client.PutAsJsonAsync("/api/StockTransfer/UpdateStockTransfer", new
			{
				id,
				quantity = 6,
				transferDate = DateTime.Now
			}));
		}

		[Fact]
		public async Task MarketRequestsWorkWithoutAProductName()
		{
			await AddStock();
			await AssertStatus(HttpStatusCode.OK, Transfer("Milk"));

			await AssertStatus(HttpStatusCode.OK, client.PutAsJsonAsync("/api/MarketInventory/UpdateMarketProduct", new
			{
				marketId,
				productId,
				productQuantity = 8,
				productPrice = 3,
				arrivalDate = DateTime.Now
			}));
			await AssertStatus(HttpStatusCode.OK, client.PostAsJsonAsync("/api/Sale/CreateSale", new
			{
				marketId,
				saleDate = DateTime.Now,
				products = new[] { new { productId, quantity = 1 } }
			}));
		}

		// Older clients may still send a name.
		[Fact]
		public async Task ASentNameIsIgnored()
		{
			await AddStock();

			await AssertStatus(HttpStatusCode.OK, Transfer("Wrong"));
			Assert.Equal("Milk", await ListedName());

			await AssertStatus(HttpStatusCode.OK, client.PutAsJsonAsync("/api/MarketInventory/UpdateMarketProduct", new
			{
				marketId,
				productId,
				productName = "Wrong",
				productQuantity = 8,
				productPrice = 3,
				arrivalDate = DateTime.Now
			}));
			Assert.Equal("Milk", await ListedName());
		}

		[Fact]
		public async Task MarketListShowsTheNewNameOfARenamedProduct()
		{
			await AddStock();
			await AssertStatus(HttpStatusCode.OK, Transfer("Milk"));

			await AssertStatus(HttpStatusCode.OK, client.PutAsJsonAsync("/api/Product/UpdateProduct", new
			{
				id = productId,
				productName = "Milk 1L",
				price = 2,
				createDate = DateTime.Now,
				expireDate = DateTime.Now.AddDays(7)
			}));

			Assert.Equal("Milk 1L", await ListedName());
		}

		public async Task InitializeAsync()
		{
			client = await factory.CreateSignedInClient();

			using var context = factory.CreateContext();
			var admin = await context.Users.SingleAsync();
			var product = new Product { ProductName = "Milk", Price = 2, CreateDate = DateTime.Now, ExpireDate = DateTime.Now.AddDays(7) };
			var wareHouse = new WareHouse { Name = "Main", Location = "Baku", ContactNumber = "000", AppUserId = admin.Id };
			var market = new Market { Name = "Center", Location = "Baku", AppUserId = admin.Id, WareHouse = wareHouse };
			context.AddRange(product, market);
			await context.SaveChangesAsync();

			productId = product.Id;
			wareHouseId = wareHouse.Id;
			marketId = market.Id;
		}

		public async Task DisposeAsync()
		{
			await factory.DisposeAsync();
		}

		private async Task AddStock()
		{
			using var context = factory.CreateContext();
			context.Add(new WareHouseInventory { WareHouseId = wareHouseId, ProductId = productId, WareHouseQuantity = 10 });
			await context.SaveChangesAsync();
		}

		private Task<HttpResponseMessage> Transfer(string productName)
		{
			return client.PostAsJsonAsync("/api/StockTransfer/CreateStockTransfer", new
			{
				wareHouseId,
				marketId,
				productId,
				productName,
				quantity = 5,
				transferDate = DateTime.Now
			});
		}

		private async Task<string> ListedName()
		{
			var list = await client.GetFromJsonAsync<GenericResponseApi<List<GetAllMarketProductDTO>>>($"/api/MarketInventory/AllMarketProduct?marketId={marketId}");
			return Assert.Single(list!.Data).ProductName;
		}

		private static async Task AssertStatus(HttpStatusCode expected, Task<HttpResponseMessage> request)
		{
			Assert.Equal(expected, (await request).StatusCode);
		}
	}
}
