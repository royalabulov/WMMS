using System.Net;
using System.Text;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using WMMS.Domain.Constants;
using Xunit;

namespace WMMS.Tests
{
	public class RoleAccessTests : IClassFixture<RoleAccessTests.Clients>
	{
		private const string Admin = RoleNames.Admin;
		private const string Manager = RoleNames.Manager;
		private const string WareHouse = RoleNames.WareHouse;

		private static readonly string[] Everyone = { Admin, Manager, WareHouse };

		private static readonly string[] LoginEndpoints =
		{
			"POST /api/Login/Login",
			"POST /api/Login/LogOut",
			"POST /api/Login/LoginWithRefreshToken",
			"POST /api/Login/PasswordReset"
		};

		private static readonly Dictionary<string, string[]> AllowedRoles = new()
		{
			["GET /api/Register/GetAllUser"] = new[] { Admin },
			["GET /api/Register/GetRolesToUser"] = new[] { Admin },
			["POST /api/Register/CreateStorekeeper"] = new[] { Admin },
			["POST /api/Register/CreateMarketManager"] = new[] { Admin },
			["POST /api/Register/AssignRoleToUser"] = new[] { Admin },

			["GET /api/Role/GetAllRole"] = new[] { Admin },
			["POST /api/Role/CreateRole"] = new[] { Admin },
			["PUT /api/Role/UpdateRole"] = new[] { Admin },
			["DELETE /api/Role/DeleteRole"] = new[] { Admin },

			["GET /api/Product/GetAllProduct"] = Everyone,
			["POST /api/Product/CreateProduct"] = new[] { Admin, WareHouse },
			["PUT /api/Product/UpdateProduct"] = new[] { Admin, WareHouse },
			["DELETE /api/Product/DeleteProduct"] = new[] { Admin },

			["GET /api/WareHouse/GetAllWareHouse"] = Everyone,
			["POST /api/WareHouse/CreateWareHouse"] = new[] { WareHouse },
			["PUT /api/WareHouse/UpdateWareHouse"] = new[] { Admin, WareHouse },
			["DELETE /api/WareHouse/DeleteWareHouse"] = new[] { Admin },

			["GET /api/WareHouseInventory/GetAllWareHouseProduct"] = new[] { Admin, WareHouse },
			["POST /api/WareHouseInventory/CreateWareHouseProduct"] = new[] { Admin, WareHouse },
			["PUT /api/WareHouseInventory/UpdateWareHouseProduct"] = new[] { Admin, WareHouse },
			["DELETE /api/WareHouseInventory/DeleteProduct"] = new[] { Admin, WareHouse },

			["GET /api/Market/GetAllMarket"] = Everyone,
			["POST /api/Market/CreateMarket"] = new[] { Manager },
			["PUT /api/Market/UpdateMarket"] = new[] { Admin, Manager },
			["DELETE /api/Market/DeleteMarket"] = new[] { Admin },

			["GET /api/MarketInventory/AllMarketProduct"] = new[] { Admin, Manager },
			["PUT /api/MarketInventory/UpdateMarketProduct"] = new[] { Admin, Manager },
			["DELETE /api/MarketInventory/DeleteProduct"] = new[] { Admin, Manager },

			["GET /api/StockTransfer/GetWareHouseTransfer"] = new[] { Admin, WareHouse },
			["GET /api/StockTransfer/GetMarketTransfer"] = new[] { Admin, Manager },
			["POST /api/StockTransfer/CreateStockTransfer"] = new[] { Admin, WareHouse },
			["PUT /api/StockTransfer/UpdateStockTransfer"] = new[] { Admin, WareHouse },
			["DELETE /api/StockTransfer/DeleteStockTransfer"] = new[] { Admin, WareHouse },

			["GET /api/Sale/GetAllSale"] = new[] { Admin, Manager },
			["POST /api/Sale/CreateSale"] = new[] { Admin, Manager }
		};

		private readonly Clients clients;

		public RoleAccessTests(Clients clients)
		{
			this.clients = clients;
		}

		public static IEnumerable<object[]> ProtectedEndpoints => AllowedRoles.Keys.Select(x => new object[] { x });

		[Theory]
		[MemberData(nameof(ProtectedEndpoints))]
		public async Task EndpointNeedsToken(string endpoint)
		{
			var response = await Send(clients.Anonymous, endpoint);

			Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		}

		[Theory]
		[MemberData(nameof(ProtectedEndpoints))]
		public async Task EndpointAcceptsOnlyItsRoles(string endpoint)
		{
			var accepted = new List<string>();

			foreach (var role in Everyone)
			{
				if (!await IsRejectedByRole(await Send(clients.ByRole[role], endpoint)))
				{
					accepted.Add(role);
				}
			}

			Assert.Equal(AllowedRoles[endpoint], accepted);
		}

		// Fails when an endpoint is added without stating here who may call it.
		[Fact]
		public void EveryEndpointIsListed()
		{
			var endpoints = clients.Factory.Services
				.GetRequiredService<EndpointDataSource>()
				.Endpoints
				.OfType<RouteEndpoint>()
				.Select(x => $"{x.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods.Single()} /{x.RoutePattern.RawText}")
				.Order();

			Assert.Equal(AllowedRoles.Keys.Concat(LoginEndpoints).Order(), endpoints);
		}

		// A wrong role gets an empty 403. An ownership check answers 403 with a message.
		private static async Task<bool> IsRejectedByRole(HttpResponseMessage response)
		{
			Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
			Assert.NotEqual(HttpStatusCode.MethodNotAllowed, response.StatusCode);

			return response.StatusCode == HttpStatusCode.Forbidden
				&& (await response.Content.ReadAsStringAsync()).Length == 0;
		}

		private static Task<HttpResponseMessage> Send(HttpClient client, string endpoint)
		{
			var parts = endpoint.Split(' ');
			var request = new HttpRequestMessage(new HttpMethod(parts[0]), parts[1]);

			if (parts[0] is "POST" or "PUT")
			{
				request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
			}

			return client.SendAsync(request);
		}

		public class Clients : IAsyncLifetime
		{
			public ApiFactory Factory { get; } = new();
			public HttpClient Anonymous { get; private set; } = null!;
			public Dictionary<string, HttpClient> ByRole { get; } = new();

			public async Task InitializeAsync()
			{
				Anonymous = Factory.CreateClient();

				var admin = await Factory.CreateSignedInClient();
				ByRole[Admin] = admin;
				ByRole[Manager] = await Factory.CreateManager(admin, "manager@wmms.test");
				ByRole[WareHouse] = await Factory.CreateStorekeeper(admin, "storekeeper@wmms.test");
			}

			public async Task DisposeAsync()
			{
				await Factory.DisposeAsync();
			}
		}
	}
}
