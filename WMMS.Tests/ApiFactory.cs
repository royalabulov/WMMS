using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WarehouseMarketManagementSystem_WMMS_.Controllers;
using WMMS.BLL.Model.DTO_s.JwtDTO_s;
using WMMS.BLL.Model.DTO_s.LoginDTO_s;
using WMMS.BLL.Model.GenericResponseApi;
using WMMS.DAL.Context;

namespace WMMS.Tests
{
	public class ApiFactory : WebApplicationFactory<LoginController>
	{
		public const string AdminEmail = "admin@wmms.test";
		public const string AdminPassword = "Test-Admin-1!";

		private readonly string databaseName = Guid.NewGuid().ToString();
		private readonly string jwtSecret;

		public ApiFactory(string jwtSecret = "test-only-signing-key-0123456789-0123456789")
		{
			this.jwtSecret = jwtSecret;
		}

		public async Task<HttpClient> CreateSignedInClient(string email = AdminEmail, string password = AdminPassword)
		{
			var client = CreateClient();

			var login = await client.PostAsJsonAsync("/api/Login/Login", new LoginCreateDTO { Email = email, Password = password });
			login.EnsureSuccessStatusCode();

			var body = await login.Content.ReadFromJsonAsync<GenericResponseApi<GenerateTokenResponse>>();
			client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.Data.Token);
			return client;
		}

		protected virtual void ConfigureDatabase(DbContextOptionsBuilder options)
		{
			options.UseInMemoryDatabase(databaseName);
		}

		protected override void ConfigureWebHost(IWebHostBuilder builder)
		{
			builder.UseSetting("AppSettings:Secret", jwtSecret);
			builder.UseSetting("AdminUser:Email", AdminEmail);
			builder.UseSetting("AdminUser:Password", AdminPassword);

			builder.ConfigureServices(services =>
			{
				services.RemoveAll<DbContextOptions<AppDBContext>>();
				services.RemoveAll<IDbContextOptionsConfiguration<AppDBContext>>();
				services.AddDbContext<AppDBContext>(ConfigureDatabase);
			});
		}
	}
}
