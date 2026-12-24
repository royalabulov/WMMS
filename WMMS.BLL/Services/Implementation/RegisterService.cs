using AutoMapper;
using Microsoft.AspNetCore.Identity;
using WMMS.BLL.Model.DTO_s.RegisterDTO_s;
using WMMS.BLL.Model.GenericResponseApi;
using WMMS.BLL.Services.Interface;
using WMMS.Domain.Constants;
using WMMS.Domain.Entities;

namespace WMMS.BLL.Services.Implementation
{
	public class RegisterService : IRegisterService
	{
		private readonly UserManager<AppUser> userManager;
		private readonly IMapper mapper;

		public RegisterService(UserManager<AppUser> userManager, IMapper mapper)
		{
			this.userManager = userManager;
			this.mapper = mapper;
		}

		public async Task<GenericResponseApi<bool>> CreateMarketManager(CreateMarketManagerDTO createMarketManager)
		{
			return await CreateUser(mapper.Map<AppUser>(createMarketManager), createMarketManager.Password, RoleNames.Manager);
		}

		public async Task<GenericResponseApi<bool>> CreateStorekeeper(CreateStorekeeperDTO createStorekeeper)
		{
			return await CreateUser(mapper.Map<AppUser>(createStorekeeper), createStorekeeper.Password, RoleNames.WareHouse);
		}

		private async Task<GenericResponseApi<bool>> CreateUser(AppUser user, string password, string roleName)
		{
			var response = new GenericResponseApi<bool>();

			var existingUser = await userManager.FindByEmailAsync(user.Email);

			if (existingUser != null)
			{
				response.Failure("User with this email already exists.", 409);
				return response;
			}

			var createResult = await userManager.CreateAsync(user, password);

			if (!createResult.Succeeded)
			{
				response.Failure(createResult.Errors.Select(x => x.Description).ToList(), 400);
				return response;
			}

			var addToRoleResult = await userManager.AddToRoleAsync(user, roleName);

			if (!addToRoleResult.Succeeded)
			{
				await userManager.DeleteAsync(user);
				response.Failure("Failed to assign role. User creation has been rolled back.", 500);
				return response;
			}

			response.Success(true);
			return response;
		}
	}
}
