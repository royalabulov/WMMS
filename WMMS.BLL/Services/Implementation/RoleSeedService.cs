using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using WMMS.BLL.Services.Interface;
using WMMS.Domain.Constants;
using WMMS.Domain.Entities;

namespace WMMS.BLL.Services.Implementation
{
	public class RoleSeedService : IRoleSeedService
	{
		private readonly RoleManager<AppRole> roleManager;
		private readonly UserManager<AppUser> userManager;
		private readonly IConfiguration configuration;
		private readonly ILogger<RoleSeedService> logger;

		public RoleSeedService(RoleManager<AppRole> roleManager, UserManager<AppUser> userManager, IConfiguration configuration, ILogger<RoleSeedService> logger)
		{
			this.roleManager = roleManager;
			this.userManager = userManager;
			this.configuration = configuration;
			this.logger = logger;
		}

		public async Task SeedAsync()
		{
			string[] roles = { RoleNames.Admin, RoleNames.Manager, RoleNames.WareHouse };

			foreach (var roleName in roles)
			{
				if (!await roleManager.RoleExistsAsync(roleName))
				{
					CheckResult(await roleManager.CreateAsync(new AppRole { Name = roleName }));
				}
			}

			var admins = await userManager.GetUsersInRoleAsync(RoleNames.Admin);

			if (admins.Any())
			{
				return;
			}

			var email = configuration["AdminUser:Email"];
			var password = configuration["AdminUser:Password"];

			if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
			{
				logger.LogWarning("Admin user not found. Set AdminUser:Email and AdminUser:Password to create it.");
				return;
			}

			var user = await userManager.FindByEmailAsync(email);

			if (user == null)
			{
				user = new AppUser { UserName = email, Email = email };
				CheckResult(await userManager.CreateAsync(user, password));
			}
			else if (!await userManager.CheckPasswordAsync(user, password))
			{
				throw new InvalidOperationException("AdminUser:Email belongs to an existing user with a different password.");
			}

			CheckResult(await userManager.AddToRoleAsync(user, RoleNames.Admin));
		}

		private static void CheckResult(IdentityResult result)
		{
			if (!result.Succeeded)
			{
				throw new InvalidOperationException(string.Join(" ", result.Errors.Select(x => x.Description)));
			}
		}
	}
}
