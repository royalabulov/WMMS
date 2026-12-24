using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WarehouseMarketManagementSystem_WMMS_.Controllers;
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
				services.AddDbContext<AppDBContext>(ConfigureDatabase);
			});
		}
	}
}
