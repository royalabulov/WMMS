using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using WMMS.Domain.Entities;
using Xunit;

namespace WMMS.Tests
{
	public class SaleValidationTests : IAsyncLifetime
	{
		private const int StartingStock = 10;

		private static readonly DateTime Today = DateTime.Today;

		private readonly SqlServerApiFactory factory = new();
		private HttpClient client = null!;
		private int marketId;

		[Fact]
		public async Task ExpiredProductCannotBeSold()
		{
			var milk = await AddProduct("Milk", Today.AddDays(-1));

			await AssertRejected(Sell(Today, (milk, 1)));
		}

		[Fact]
		public async Task ProductCanBeSoldOnItsLastDay()
		{
			var milk = await AddProduct("Milk", Today);

			await AssertSold(Sell(Today.AddHours(18), (milk, 1)));
		}

		[Fact]
		public async Task SaleMadeBeforeTheExpiryDateCanBeRecordedLater()
		{
			var milk = await AddProduct("Milk", Today.AddDays(-1));

			await AssertSold(Sell(Today.AddDays(-2), (milk, 1)));
		}

		[Fact]
		public async Task ProductWithoutExpiryDateCanBeSold()
		{
			var plate = await AddProduct("Plate", default);

			await AssertSold(Sell(Today, (plate, 1)));
		}

		[Fact]
		public async Task NothingIsSoldWhenOneProductIsShort()
		{
			var milk = await AddProduct("Milk", Today.AddDays(7));
			var bread = await AddProduct("Bread", Today.AddDays(7));

			await AssertRejected(Sell(Today, (milk, 1), (bread, StartingStock + 1)));
		}

		[Fact]
		public async Task SaleNeedsADate()
		{
			var milk = await AddProduct("Milk", Today.AddDays(7));

			await AssertRejected(client.PostAsJsonAsync("/api/Sale/CreateSale", new
			{
				marketId,
				products = new[] { new { productId = milk, productName = "Milk", quantity = 1 } }
			}));
		}

		[Fact]
		public async Task SaleNeedsAtLeastOneProduct()
		{
			await AssertRejected(Sell(Today));
		}

		public async Task InitializeAsync()
		{
			client = await factory.CreateSignedInClient();

			using var context = factory.CreateContext();
			var admin = await context.Users.SingleAsync();
			var wareHouse = new WareHouse { Name = "Main", Location = "Baku", ContactNumber = "000", AppUserId = admin.Id };
			var market = new Market { Name = "Center", Location = "Baku", AppUserId = admin.Id, WareHouse = wareHouse };
			context.Add(market);
			await context.SaveChangesAsync();
			marketId = market.Id;
		}

		public async Task DisposeAsync()
		{
			await factory.DisposeAsync();
		}

		private async Task<int> AddProduct(string productName, DateTime expireDate)
		{
			using var context = factory.CreateContext();
			var product = new Product { ProductName = productName, Price = 2, CreateDate = Today.AddDays(-30), ExpireDate = expireDate };
			context.Add(new MarketInventory { MarketId = marketId, Product = product, ProductName = productName, ProductQuantity = StartingStock });
			await context.SaveChangesAsync();
			return product.Id;
		}

		private Task<HttpResponseMessage> Sell(DateTime saleDate, params (int Id, int Quantity)[] products)
		{
			return client.PostAsJsonAsync("/api/Sale/CreateSale", new
			{
				marketId,
				saleDate,
				products = products.Select(x => new { productId = x.Id, productName = "Any", quantity = x.Quantity })
			});
		}

		private async Task AssertSold(Task<HttpResponseMessage> request)
		{
			Assert.Equal(HttpStatusCode.OK, (await request).StatusCode);

			using var context = factory.CreateContext();
			Assert.Equal(1, await context.Sales.CountAsync());
		}

		private async Task AssertRejected(Task<HttpResponseMessage> request)
		{
			Assert.Equal(HttpStatusCode.BadRequest, (await request).StatusCode);

			using var context = factory.CreateContext();
			Assert.Equal(0, await context.Sales.CountAsync());
			Assert.True(await context.MarketInventories.AllAsync(x => x.ProductQuantity == StartingStock));
		}
	}
}
