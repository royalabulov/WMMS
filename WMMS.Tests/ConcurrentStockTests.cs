using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using WMMS.BLL.Model.DTO_s.JwtDTO_s;
using WMMS.BLL.Model.DTO_s.LoginDTO_s;
using WMMS.BLL.Model.GenericResponseApi;
using WMMS.Domain.Entities;
using Xunit;

namespace WMMS.Tests
{
	public class ConcurrentStockTests : IAsyncLifetime
	{
		private readonly SqlServerApiFactory factory = new();
		private HttpClient client = null!;
		private int productId;
		private int wareHouseId;
		private int marketId;

		[Fact]
		public async Task LastItemCanOnlyBeSoldOnce()
		{
			await AddMarketStock(1);

			var statuses = await SendTwice("/api/Sale/CreateSale", new
			{
				marketId,
				saleDate = DateTime.Now,
				products = new[] { new { productId, productName = "Milk", quantity = 1 } }
			});

			Assert.Equal(new[] { HttpStatusCode.OK, HttpStatusCode.Conflict }, statuses);

			using var context = factory.CreateContext();
			Assert.Equal(1, await context.Sales.CountAsync());
			Assert.Equal(0, (await context.MarketInventories.SingleAsync()).ProductQuantity);
		}

		[Fact]
		public async Task LastItemCanOnlyBeTransferredOnce()
		{
			await AddWareHouseStock(1);

			var statuses = await SendTwice("/api/StockTransfer/CreateStockTransfer", new
			{
				wareHouseId,
				marketId,
				productId,
				productName = "Milk",
				quantity = 1,
				transferDate = DateTime.Now
			});

			Assert.Equal(new[] { HttpStatusCode.OK, HttpStatusCode.Conflict }, statuses);

			using var context = factory.CreateContext();
			Assert.Equal(1, await context.StockTransfer.CountAsync());
			Assert.Equal(0, (await context.WareHouseInventories.SingleAsync()).WareHouseQuantity);
			Assert.Equal(1, (await context.MarketInventories.SingleAsync()).ProductQuantity);
		}

		[Fact]
		public async Task NewProductGetsOneStockRowPerWareHouse()
		{
			var statuses = await SendTwice("/api/WareHouseInventory/CreateWareHouseProduct", new
			{
				wareHouseId,
				productId,
				productName = "Milk",
				productQuantity = 5,
				arrivalDate = DateTime.Now
			});

			Assert.Equal(new[] { HttpStatusCode.OK, HttpStatusCode.Conflict }, statuses);

			using var context = factory.CreateContext();
			Assert.Equal(5, (await context.WareHouseInventories.SingleAsync()).WareHouseQuantity);
		}

		public async Task InitializeAsync()
		{
			client = factory.CreateClient();

			var login = await client.PostAsJsonAsync("/api/Login/Login", new LoginCreateDTO
			{
				Email = ApiFactory.AdminEmail,
				Password = ApiFactory.AdminPassword
			});
			login.EnsureSuccessStatusCode();

			var body = await login.Content.ReadFromJsonAsync<GenericResponseApi<GenerateTokenResponse>>();
			client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.Data.Token);

			using var context = factory.CreateContext();
			var admin = await context.Users.SingleAsync();
			var product = new Product { ProductName = "Milk", Price = 2, CreateDate = DateTime.Now, ExpireDate = DateTime.Now.AddDays(7) };
			var wareHouse = new WareHouse { Name = "Main", Location = "Baku", ContactNumber = "000", AppUserId = admin.Id };
			var market = new Market { Name = "Center", Location = "Baku", AppUserId = admin.Id, WareHouse = wareHouse };
			context.AddRange(product, wareHouse, market);
			await context.SaveChangesAsync();

			productId = product.Id;
			wareHouseId = wareHouse.Id;
			marketId = market.Id;
		}

		public async Task DisposeAsync()
		{
			await factory.DisposeAsync();
		}

		private async Task AddMarketStock(int quantity)
		{
			using var context = factory.CreateContext();
			context.Add(new MarketInventory { MarketId = marketId, ProductId = productId, ProductName = "Milk", ProductQuantity = quantity });
			await context.SaveChangesAsync();
		}

		private async Task AddWareHouseStock(int quantity)
		{
			using var context = factory.CreateContext();
			context.Add(new WareHouseInventory { WareHouseId = wareHouseId, ProductId = productId, WareHouseQuantity = quantity });
			await context.SaveChangesAsync();
		}

		private async Task<HttpStatusCode[]> SendTwice(string url, object body)
		{
			factory.SaveGate.Arm();

			var responses = await Task.WhenAll(client.PostAsJsonAsync(url, body), client.PostAsJsonAsync(url, body));

			return responses.Select(x => x.StatusCode).Order().ToArray();
		}
	}
}
