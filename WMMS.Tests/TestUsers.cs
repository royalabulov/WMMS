using System.Net.Http.Json;
using WMMS.BLL.Model.DTO_s.RegisterDTO_s;

namespace WMMS.Tests
{
	// Creates accounts through the API, the same way an admin would.
	public static class TestUsers
	{
		private const string Password = "Test-User-1!";

		public static async Task<HttpClient> CreateStorekeeper(this ApiFactory factory, HttpClient admin, string email)
		{
			var response = await admin.PostAsJsonAsync("/api/Register/CreateStorekeeper", new CreateStorekeeperDTO
			{
				FirsName = "Test",
				LastName = "Storekeeper",
				Email = email,
				Password = Password,
				ConfirmPassword = Password
			});
			response.EnsureSuccessStatusCode();

			return await factory.CreateSignedInClient(email, Password);
		}

		public static async Task<HttpClient> CreateManager(this ApiFactory factory, HttpClient admin, string email)
		{
			var response = await admin.PostAsJsonAsync("/api/Register/CreateMarketManager", new CreateMarketManagerDTO
			{
				FirsName = "Test",
				LastName = "Manager",
				Email = email,
				Password = Password,
				ConfrimPassword = Password
			});
			response.EnsureSuccessStatusCode();

			return await factory.CreateSignedInClient(email, Password);
		}
	}
}
