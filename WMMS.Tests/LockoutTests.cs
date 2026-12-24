using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WMMS.BLL.Model.DTO_s.LoginDTO_s;
using WMMS.DAL.Context;
using Xunit;

namespace WMMS.Tests
{
	public class LockoutTests : IAsyncLifetime
	{
		private const string WrongPassword = "Wrong-Password-1!";
		private const string NewPassword = "New-Password-1!";

		private readonly ApiFactory factory = new();
		private HttpClient client = null!;

		[Fact]
		public async Task FiveWrongPasswordsLockTheAccount()
		{
			await Repeat(5, () => Login(WrongPassword));

			Assert.Equal(HttpStatusCode.Unauthorized, (await Login(ApiFactory.AdminPassword)).StatusCode);
		}

		[Fact]
		public async Task SuccessfulLoginClearsEarlierMistakes()
		{
			await Repeat(4, () => Login(WrongPassword));
			Assert.Equal(HttpStatusCode.OK, (await Login(ApiFactory.AdminPassword)).StatusCode);

			await Repeat(4, () => Login(WrongPassword));
			Assert.Equal(HttpStatusCode.OK, (await Login(ApiFactory.AdminPassword)).StatusCode);
		}

		[Fact]
		public async Task LockLastsFifteenMinutes()
		{
			await Repeat(5, () => Login(WrongPassword));

			using (var scope = factory.Services.CreateScope())
			{
				var context = scope.ServiceProvider.GetRequiredService<AppDBContext>();
				var user = await context.Users.SingleAsync();
				Assert.NotNull(user.LockoutEnd);
				Assert.InRange(user.LockoutEnd.Value - DateTimeOffset.UtcNow, TimeSpan.FromMinutes(14), TimeSpan.FromMinutes(15));

				user.LockoutEnd = DateTimeOffset.UtcNow.AddSeconds(-1);
				await context.SaveChangesAsync();
			}

			Assert.Equal(HttpStatusCode.OK, (await Login(ApiFactory.AdminPassword)).StatusCode);
		}

		[Fact]
		public async Task PasswordResetCountsWrongPasswordsToo()
		{
			await Repeat(5, () => ResetPassword(WrongPassword));

			Assert.Equal(HttpStatusCode.Unauthorized, (await Login(ApiFactory.AdminPassword)).StatusCode);
		}

		[Fact]
		public async Task LockedAccountCannotResetItsPassword()
		{
			await Repeat(5, () => Login(WrongPassword));

			Assert.Equal(HttpStatusCode.BadRequest, (await ResetPassword(ApiFactory.AdminPassword)).StatusCode);
		}

		[Fact]
		public async Task PasswordResetWorksWithTheCurrentPassword()
		{
			Assert.Equal(HttpStatusCode.OK, (await ResetPassword(ApiFactory.AdminPassword)).StatusCode);

			Assert.Equal(HttpStatusCode.OK, (await Login(NewPassword)).StatusCode);
		}

		[Fact]
		public async Task GuessesSentTogetherAreAllCounted()
		{
			await using var sqlFactory = new SqlServerApiFactory();
			var sqlClient = sqlFactory.CreateClient();

			await Task.WhenAll(Enumerable.Range(0, 20).Select(i =>
				sqlClient.PostAsJsonAsync("/api/Login/Login", new LoginCreateDTO { Email = ApiFactory.AdminEmail, Password = $"{WrongPassword}{i}" })));

			using var context = sqlFactory.CreateContext();
			Assert.NotNull((await context.Users.SingleAsync()).LockoutEnd);
		}

		// Otherwise the answer would show which emails have an account.
		[Fact]
		public async Task LockedAndUnknownAccountsGetTheSameLoginAnswer()
		{
			await Repeat(5, () => Login(WrongPassword));

			var locked = await Login(ApiFactory.AdminPassword);
			var unknown = await Login(WrongPassword, "nobody@wmms.test");

			Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
			Assert.Equal(unknown.StatusCode, locked.StatusCode);
			Assert.Equal(await unknown.Content.ReadAsStringAsync(), await locked.Content.ReadAsStringAsync());
		}

		public Task InitializeAsync()
		{
			client = factory.CreateClient();
			return Task.CompletedTask;
		}

		public async Task DisposeAsync()
		{
			await factory.DisposeAsync();
		}

		private Task<HttpResponseMessage> Login(string password, string email = ApiFactory.AdminEmail)
		{
			return client.PostAsJsonAsync("/api/Login/Login", new LoginCreateDTO { Email = email, Password = password });
		}

		private Task<HttpResponseMessage> ResetPassword(string currentPassword)
		{
			return client.PostAsJsonAsync("/api/Login/PasswordReset", new { email = ApiFactory.AdminEmail, currentPassword, newPassword = NewPassword });
		}

		private static async Task Repeat(int times, Func<Task<HttpResponseMessage>> request)
		{
			for (var i = 0; i < times; i++)
			{
				Assert.False((await request()).IsSuccessStatusCode);
			}
		}
	}
}
