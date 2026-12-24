using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WMMS.DAL.Context;
using WMMS.Domain.Entities;
using Xunit;

namespace WMMS.Tests
{
	// Two storekeepers and two managers, each with their own warehouse or market.
	// Market A is supplied by warehouse A, market B by warehouse B.
	public class OwnershipTests : IAsyncLifetime
	{
		private const int StartingStock = 10;

		private readonly SqlServerApiFactory factory = new();
		private HttpClient admin = null!;
		private HttpClient storekeeperA = null!;
		private HttpClient storekeeperB = null!;
		private HttpClient managerA = null!;
		private HttpClient managerB = null!;
		private int productId;
		private int wareHouseA;
		private int wareHouseB;
		private int marketA;
		private int marketB;

		[Fact]
		public async Task ManagerSeesOnlyOwnMarket()
		{
			foreach (var url in new[] { "/api/MarketInventory/AllMarketProduct", "/api/StockTransfer/GetMarketTransfer", "/api/Sale/GetAllSale" })
			{
				await AssertDenied(managerB.GetAsync($"{url}?marketId={marketA}"));
				await AssertNotDenied(managerA.GetAsync($"{url}?marketId={marketA}"));
			}
		}

		[Fact]
		public async Task StorekeeperSeesOnlyOwnWareHouse()
		{
			foreach (var url in new[] { "/api/WareHouseInventory/GetAllWareHouseProduct", "/api/StockTransfer/GetWareHouseTransfer" })
			{
				await AssertDenied(storekeeperB.GetAsync($"{url}?wareHouseId={wareHouseA}"));
				await AssertNotDenied(storekeeperA.GetAsync($"{url}?wareHouseId={wareHouseA}"));
			}
		}

		[Fact]
		public async Task ManagerSellsOnlyFromOwnMarket()
		{
			await AssertDenied(Sell(managerB, marketA, 1));
			Assert.Equal(StartingStock, await MarketStock(marketA));

			await AssertOk(Sell(managerA, marketA, 1));
			Assert.Equal(StartingStock - 1, await MarketStock(marketA));
		}

		[Fact]
		public async Task ManagerChangesOnlyOwnMarketStock()
		{
			var change = new { marketId = marketA, productId, productName = "Milk", productQuantity = 99, productPrice = 2, arrivalDate = DateTime.Now };
			var delete = $"/api/MarketInventory/DeleteProduct?productId={productId}&marketId={marketA}";

			await AssertDenied(managerB.PutAsJsonAsync("/api/MarketInventory/UpdateMarketProduct", change));
			await AssertDenied(managerB.DeleteAsync(delete));
			Assert.Equal(StartingStock, await MarketStock(marketA));

			await AssertOk(managerA.PutAsJsonAsync("/api/MarketInventory/UpdateMarketProduct", change));
			Assert.Equal(99, await MarketStock(marketA));
			await AssertOk(managerA.DeleteAsync(delete));
		}

		[Fact]
		public async Task StorekeeperChangesOnlyOwnWareHouseStock()
		{
			var add = new { wareHouseId = wareHouseA, productId, productName = "Milk", productQuantity = 5, arrivalDate = DateTime.Now };
			var change = new { wareHouseId = wareHouseA, productId, productName = "Milk", wareHouseQuantity = 99, productPrice = 2, arrivalDate = DateTime.Now };
			var delete = $"/api/WareHouseInventory/DeleteProduct?productId={productId}&WareHouseInventoryId={wareHouseA}";

			await AssertDenied(storekeeperB.PostAsJsonAsync("/api/WareHouseInventory/CreateWareHouseProduct", add));
			await AssertDenied(storekeeperB.PutAsJsonAsync("/api/WareHouseInventory/UpdateWareHouseProduct", change));
			await AssertDenied(storekeeperB.DeleteAsync(delete));
			Assert.Equal(StartingStock, await WareHouseStock(wareHouseA));

			await AssertOk(storekeeperA.PostAsJsonAsync("/api/WareHouseInventory/CreateWareHouseProduct", add));
			Assert.Equal(StartingStock + 5, await WareHouseStock(wareHouseA));
			await AssertOk(storekeeperA.PutAsJsonAsync("/api/WareHouseInventory/UpdateWareHouseProduct", change));
			Assert.Equal(99, await WareHouseStock(wareHouseA));
			await AssertOk(storekeeperA.DeleteAsync(delete));
		}

		[Fact]
		public async Task StorekeeperTransfersOnlyFromOwnWareHouseToItsMarket()
		{
			await AssertDenied(Transfer(storekeeperB, wareHouseA, marketA, 1));
			await AssertDenied(Transfer(storekeeperA, wareHouseA, marketB, 1));
			Assert.Equal(StartingStock, await WareHouseStock(wareHouseA));

			await AssertOk(Transfer(storekeeperA, wareHouseA, marketA, 1));
			Assert.Equal(StartingStock - 1, await WareHouseStock(wareHouseA));
			Assert.Equal(StartingStock + 1, await MarketStock(marketA));
		}

		[Fact]
		public async Task StorekeeperChangesOnlyOwnTransfers()
		{
			await AssertOk(Transfer(storekeeperA, wareHouseA, marketA, 1));
			var id = await Read(x => x.StockTransfer.Select(t => t.Id).SingleAsync());
			var change = new { id, productName = "Milk", quantity = 3, transferDate = DateTime.Now, wareHouseInventoryId = 0 };

			await AssertDenied(storekeeperB.PutAsJsonAsync("/api/StockTransfer/UpdateStockTransfer", change));
			await AssertDenied(storekeeperB.DeleteAsync($"/api/StockTransfer/DeleteStockTransfer?id={id}"));
			Assert.Equal(StartingStock - 1, await WareHouseStock(wareHouseA));

			await AssertOk(storekeeperA.PutAsJsonAsync("/api/StockTransfer/UpdateStockTransfer", change));
			Assert.Equal(StartingStock - 3, await WareHouseStock(wareHouseA));
			await AssertOk(storekeeperA.DeleteAsync($"/api/StockTransfer/DeleteStockTransfer?id={id}"));
			Assert.Equal(StartingStock, await WareHouseStock(wareHouseA));
		}

		[Fact]
		public async Task OwnersEditOnlyTheirOwnDetails()
		{
			var market = new { id = marketA, name = "New", location = "Ganja" };
			var wareHouse = new { id = wareHouseA, name = "New", location = "Ganja", contactNumber = "111" };

			await AssertDenied(managerB.PutAsJsonAsync("/api/Market/UpdateMarket", market));
			await AssertDenied(storekeeperB.PutAsJsonAsync("/api/WareHouse/UpdateWareHouse", wareHouse));

			await AssertOk(managerA.PutAsJsonAsync("/api/Market/UpdateMarket", market));
			await AssertOk(storekeeperA.PutAsJsonAsync("/api/WareHouse/UpdateWareHouse", wareHouse));
		}

		[Fact]
		public async Task AdminWorksWithAnyMarketAndWareHouse()
		{
			await AssertOk(Transfer(admin, wareHouseA, marketA, 1));
			await AssertOk(Sell(admin, marketA, 1));
			await AssertOk(admin.GetAsync($"/api/MarketInventory/AllMarketProduct?marketId={marketB}"));
			await AssertOk(admin.GetAsync($"/api/WareHouseInventory/GetAllWareHouseProduct?wareHouseId={wareHouseB}"));
		}

		public async Task InitializeAsync()
		{
			admin = await factory.CreateSignedInClient();
			storekeeperA = await factory.CreateStorekeeper(admin, "storekeeper-a@wmms.test");
			storekeeperB = await factory.CreateStorekeeper(admin, "storekeeper-b@wmms.test");
			managerA = await factory.CreateManager(admin, "manager-a@wmms.test");
			managerB = await factory.CreateManager(admin, "manager-b@wmms.test");

			wareHouseA = await CreateWareHouse(storekeeperA, "Warehouse A");
			wareHouseB = await CreateWareHouse(storekeeperB, "Warehouse B");
			marketA = await CreateMarket(managerA, "Market A", wareHouseA);
			marketB = await CreateMarket(managerB, "Market B", wareHouseB);

			using var scope = factory.Services.CreateScope();
			var context = scope.ServiceProvider.GetRequiredService<AppDBContext>();
			var product = new Product { ProductName = "Milk", Price = 2, CreateDate = DateTime.Now, ExpireDate = DateTime.Now.AddDays(7) };
			context.Add(product);
			await context.SaveChangesAsync();
			productId = product.Id;

			context.Add(new WareHouseInventory { WareHouseId = wareHouseA, ProductId = productId, WareHouseQuantity = StartingStock });
			context.Add(new MarketInventory { MarketId = marketA, ProductId = productId, ProductName = "Milk", ProductQuantity = StartingStock });
			await context.SaveChangesAsync();
		}

		public async Task DisposeAsync()
		{
			await factory.DisposeAsync();
		}

		private async Task<int> CreateWareHouse(HttpClient client, string name)
		{
			await AssertOk(client.PostAsJsonAsync("/api/WareHouse/CreateWareHouse", new { name, location = "Baku", contactNumber = "000" }));
			return await Read(x => x.WareHouse.Where(w => w.Name == name).Select(w => w.Id).SingleAsync());
		}

		private async Task<int> CreateMarket(HttpClient client, string name, int wareHouseId)
		{
			await AssertOk(client.PostAsJsonAsync("/api/Market/CreateMarket", new { name, location = "Baku", wareHouseId }));
			return await Read(x => x.Markets.Where(m => m.Name == name).Select(m => m.Id).SingleAsync());
		}

		private Task<HttpResponseMessage> Sell(HttpClient client, int marketId, int quantity)
		{
			return client.PostAsJsonAsync("/api/Sale/CreateSale", new
			{
				marketId,
				saleDate = DateTime.Now,
				products = new[] { new { productId, productName = "Milk", quantity } }
			});
		}

		private Task<HttpResponseMessage> Transfer(HttpClient client, int wareHouseId, int marketId, int quantity)
		{
			return client.PostAsJsonAsync("/api/StockTransfer/CreateStockTransfer", new
			{
				wareHouseId,
				marketId,
				productId,
				productName = "Milk",
				quantity,
				transferDate = DateTime.Now
			});
		}

		private Task<int> MarketStock(int marketId)
		{
			return Read(x => x.MarketInventories.Where(m => m.MarketId == marketId).Select(m => m.ProductQuantity).SingleAsync());
		}

		private Task<int> WareHouseStock(int wareHouseId)
		{
			return Read(x => x.WareHouseInventories.Where(w => w.WareHouseId == wareHouseId).Select(w => w.WareHouseQuantity).SingleAsync());
		}

		private async Task<int> Read(Func<AppDBContext, Task<int>> query)
		{
			using var scope = factory.Services.CreateScope();
			return await query(scope.ServiceProvider.GetRequiredService<AppDBContext>());
		}

		private static async Task AssertOk(Task<HttpResponseMessage> request)
		{
			Assert.Equal(HttpStatusCode.OK, (await request).StatusCode);
		}

		private static async Task AssertDenied(Task<HttpResponseMessage> request)
		{
			Assert.Equal(HttpStatusCode.Forbidden, (await request).StatusCode);
		}

		private static async Task AssertNotDenied(Task<HttpResponseMessage> request)
		{
			var status = (await request).StatusCode;

			Assert.NotEqual(HttpStatusCode.Forbidden, status);
			Assert.NotEqual(HttpStatusCode.Unauthorized, status);
		}
	}
}
