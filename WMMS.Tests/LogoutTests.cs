using Xunit;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using WMMS.BLL.Model.DTO_s.JwtDTO_s;
using WMMS.BLL.Model.DTO_s.LoginDTO_s;
using WMMS.BLL.Model.GenericResponseApi;

namespace WMMS.Tests
{
	public class LogoutTests
	{
		[Fact]
		public async Task RefreshTokenWorksBeforeLogout()
		{
			using var factory = new ApiFactory();
			var client = factory.CreateClient();
			var tokens = await Login(client);

			var refresh = await Refresh(client, tokens.RefreshToken);

			Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
		}

		[Fact]
		public async Task RefreshTokenIsRejectedAfterLogout()
		{
			using var factory = new ApiFactory();
			var client = factory.CreateClient();
			var tokens = await Login(client);

			client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.Token);
			var logout = await client.PostAsync("/api/Login/LogOut", null);
			Assert.Equal(HttpStatusCode.OK, logout.StatusCode);

			var refresh = await Refresh(client, tokens.RefreshToken);

			Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
		}

		[Theory]
		[InlineData("New-Password-1!", HttpStatusCode.OK, HttpStatusCode.Unauthorized)]
		[InlineData("weak", HttpStatusCode.BadRequest, HttpStatusCode.OK)]
		public async Task ChangingThePasswordRevokesTheRefreshToken(string newPassword, HttpStatusCode resetStatus, HttpStatusCode refreshStatus)
		{
			using var factory = new ApiFactory();
			var client = factory.CreateClient();
			var tokens = await Login(client);

			var reset = await client.PostAsJsonAsync("/api/Login/PasswordReset", new PasswordResetDTO
			{
				Email = ApiFactory.AdminEmail,
				CurrentPassword = ApiFactory.AdminPassword,
				NewPassword = newPassword
			});
			Assert.Equal(resetStatus, reset.StatusCode);

			var refresh = await Refresh(client, tokens.RefreshToken);

			Assert.Equal(refreshStatus, refresh.StatusCode);
		}

		private static async Task<GenerateTokenResponse> Login(HttpClient client)
		{
			var response = await client.PostAsJsonAsync("/api/Login/Login", new LoginCreateDTO
			{
				Email = ApiFactory.AdminEmail,
				Password = ApiFactory.AdminPassword
			});
			response.EnsureSuccessStatusCode();

			var body = await response.Content.ReadFromJsonAsync<GenericResponseApi<GenerateTokenResponse>>();
			return body!.Data;
		}

		private static Task<HttpResponseMessage> Refresh(HttpClient client, string refreshToken)
		{
			return client.PostAsync($"/api/Login/LoginWithRefreshToken?refreshToken={refreshToken}", null);
		}
	}
}
