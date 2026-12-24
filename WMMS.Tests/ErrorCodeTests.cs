using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using WMMS.Domain.Entities;
using Xunit;

namespace WMMS.Tests
{
	// Mistakes in a request must not look like a server failure (500).
	public class ErrorCodeTests : IAsyncLifetime
	{
		private const int MissingId = 9999;

		private readonly SqlServerApiFactory factory = new();
		private HttpClient admin = null!;
		private HttpClient storekeeper = null!;
		private HttpClient manager = null!;
		private int productId;
		private int wareHouseId;
		private int marketId;

		[Fact]
		public async Task MissingRecordsReturnNotFound()
		{
			await AssertStatus(HttpStatusCode.NotFound, admin.DeleteAsync($"/api/Product/DeleteProduct?id={MissingId}"));
			await AssertStatus(HttpStatusCode.NotFound, admin.PutAsJsonAsync("/api/WareHouse/UpdateWareHouse", new { id = MissingId, name = "New", location = "Baku", contactNumber = "000" }));
			await AssertStatus(HttpStatusCode.NotFound, AddStock(MissingId));
		}

		// Ownership checks stop other roles earlier.
		[Fact]
		public async Task AdminGetsNotFoundForMissingWareHouseOrMarket()
		{
			await AssertStatus(HttpStatusCode.OK, AddStock(productId));

			await AssertStatus(HttpStatusCode.NotFound, admin.PostAsJsonAsync("/api/WareHouseInventory/CreateWareHouseProduct", new
			{
				wareHouseId = MissingId,
				productId,
				productName = "Milk",
				productQuantity = 10,
				arrivalDate = DateTime.Now
			}));
			await AssertStatus(HttpStatusCode.NotFound, admin.PostAsJsonAsync("/api/StockTransfer/CreateStockTransfer", new
			{
				wareHouseId,
				marketId = MissingId,
				productId,
				productName = "Milk",
				quantity = 1,
				transferDate = DateTime.Now
			}));
		}

		[Fact]
		public async Task UsedEmailReturnsConflict()
		{
			await AssertStatus(HttpStatusCode.Conflict, admin.PostAsJsonAsync("/api/Register/CreateStorekeeper", new
			{
				firsName = "Test",
				lastName = "Storekeeper",
				email = "manager@wmms.test",
				password = "Test-User-1!",
				confirmPassword = "Test-User-1!"
			}));
		}

		[Fact]
		public async Task SecondOfTwoSimultaneousDeletesReturnsConflict()
		{
			factory.SaveGate.Arm();

			var responses = await Task.WhenAll(
				admin.DeleteAsync($"/api/Product/DeleteProduct?id={productId}"),
				admin.DeleteAsync($"/api/Product/DeleteProduct?id={productId}"));

			Assert.Equal(new[] { HttpStatusCode.OK, HttpStatusCode.Conflict }, responses.Select(x => x.StatusCode).Order());
		}

		[Fact]
		public async Task EmptyTransferListsReturnNotFound()
		{
			await AssertStatus(HttpStatusCode.NotFound, storekeeper.GetAsync($"/api/StockTransfer/GetWareHouseTransfer?wareHouseId={wareHouseId}"));
			await AssertStatus(HttpStatusCode.NotFound, manager.GetAsync($"/api/StockTransfer/GetMarketTransfer?marketId={marketId}"));
		}

		[Fact]
		public async Task WeakPasswordReturnsBadRequest()
		{
			await AssertStatus(HttpStatusCode.BadRequest, admin.PostAsJsonAsync("/api/Register/CreateStorekeeper", new
			{
				firsName = "Test",
				lastName = "Storekeeper",
				email = "weak@wmms.test",
				password = "123",
				confirmPassword = "123"
			}));
		}

		[Fact]
		public async Task TransferWithoutEnoughStockReturnsBadRequest()
		{
			await AssertStatus(HttpStatusCode.BadRequest, Transfer(1));

			await AssertStatus(HttpStatusCode.OK, AddStock(productId));
			await AssertStatus(HttpStatusCode.BadRequest, Transfer(11));
		}

		[Fact]
		public async Task RecordsInUseCannotBeDeleted()
		{
			await AssertStatus(HttpStatusCode.OK, AddStock(productId));
			await AssertStatus(HttpStatusCode.OK, Transfer(1));

			await AssertStatus(HttpStatusCode.Conflict, admin.DeleteAsync($"/api/Product/DeleteProduct?id={productId}"));
			await AssertStatus(HttpStatusCode.Conflict, admin.DeleteAsync($"/api/WareHouse/DeleteWareHouse?id={wareHouseId}"));
			await AssertStatus(HttpStatusCode.Conflict, admin.DeleteAsync($"/api/Market/DeleteMarket?id={marketId}"));
		}

		[Fact]
		public async Task AccountCannotOpenASecondWareHouseOrMarket()
		{
			await AssertStatus(HttpStatusCode.Conflict, CreateWareHouse());
			await AssertStatus(HttpStatusCode.Conflict, CreateMarket(manager));
		}

		[Fact]
		public async Task WareHouseCannotSupplyASecondMarket()
		{
			var otherManager = await factory.CreateManager(admin, "other-manager@wmms.test");

			await AssertStatus(HttpStatusCode.Conflict, CreateMarket(otherManager));
		}

		public async Task InitializeAsync()
		{
			admin = await factory.CreateSignedInClient();
			storekeeper = await factory.CreateStorekeeper(admin, "storekeeper@wmms.test");
			manager = await factory.CreateManager(admin, "manager@wmms.test");

			await AssertStatus(HttpStatusCode.OK, CreateWareHouse());

			using var context = factory.CreateContext();
			var product = new Product { ProductName = "Milk", Price = 2, CreateDate = DateTime.Now, ExpireDate = DateTime.Now.AddDays(7) };
			context.Add(product);
			await context.SaveChangesAsync();
			productId = product.Id;
			wareHouseId = (await context.WareHouse.SingleAsync()).Id;

			await AssertStatus(HttpStatusCode.OK, CreateMarket(manager));
			marketId = (await context.Markets.SingleAsync()).Id;
		}

		public async Task DisposeAsync()
		{
			await factory.DisposeAsync();
		}

		private Task<HttpResponseMessage> CreateWareHouse()
		{
			return storekeeper.PostAsJsonAsync("/api/WareHouse/CreateWareHouse", new { name = "Main", location = "Baku", contactNumber = "000" });
		}

		private Task<HttpResponseMessage> CreateMarket(HttpClient client)
		{
			return client.PostAsJsonAsync("/api/Market/CreateMarket", new { name = "Center", location = "Baku", wareHouseId });
		}

		private Task<HttpResponseMessage> AddStock(int id)
		{
			return storekeeper.PostAsJsonAsync("/api/WareHouseInventory/CreateWareHouseProduct", new
			{
				wareHouseId,
				productId = id,
				productName = "Milk",
				productQuantity = 10,
				arrivalDate = DateTime.Now
			});
		}

		private Task<HttpResponseMessage> Transfer(int quantity)
		{
			return storekeeper.PostAsJsonAsync("/api/StockTransfer/CreateStockTransfer", new
			{
				wareHouseId,
				marketId,
				productId,
				productName = "Milk",
				quantity,
				transferDate = DateTime.Now
			});
		}

		private static async Task AssertStatus(HttpStatusCode expected, Task<HttpResponseMessage> request)
		{
			Assert.Equal(expected, (await request).StatusCode);
		}
	}
}
