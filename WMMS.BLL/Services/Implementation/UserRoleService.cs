using Microsoft.AspNetCore.Identity;
using WMMS.BLL.Model.GenericResponseApi;
using WMMS.BLL.Services.Interface;
using WMMS.Domain.Entities;

namespace WMMS.BLL.Services.Implementation
{
	public class UserRoleService : IUserRoleService
	{
		private readonly UserManager<AppUser> userManager;
		private readonly RoleManager<AppRole> roleManager;

		public UserRoleService(UserManager<AppUser> userManager, RoleManager<AppRole> roleManager)
		{
			this.userManager = userManager;
			this.roleManager = roleManager;
		}

		public async Task<GenericResponseApi<bool>> AssignRoleToUserAsync(string id, string[] role)
		{
			var response = new GenericResponseApi<bool>();

			var getUserId = await userManager.FindByIdAsync(id.ToString());

			if (getUserId == null)
			{
				response.Failure("Id not found", 404);
				return response;
			}

			if (role == null || role.Length == 0)
			{
				response.Failure("Role is required", 400);
				return response;
			}

			foreach (var roleName in role)
			{
				if (!await roleManager.RoleExistsAsync(roleName))
				{
					response.Failure($"{roleName} role not found", 404);
					return response;
				}
			}

			var userRole = await userManager.GetRolesAsync(getUserId);

			var removeResult = await userManager.RemoveFromRolesAsync(getUserId, userRole);
			if (!removeResult.Succeeded)
			{
				response.Failure(removeResult.Errors.Select(x => x.Description).ToList(), 400);
				return response;
			}

			var addResult = await userManager.AddToRolesAsync(getUserId, role);
			if (!addResult.Succeeded)
			{
				response.Failure(addResult.Errors.Select(x => x.Description).ToList(), 400);
				return response;
			}

			response.Success(true);
			return response;
		}

		public async Task<GenericResponseApi<string[]>> GetRolesToUserAsync(string userIdOrName)
		{
			var response = new GenericResponseApi<string[]>();

			var getUserId = await userManager.FindByIdAsync(userIdOrName);

			if (getUserId == null)
			{
				response.Failure("Id not found", 404);
				return response;
			}

			var userRole = await userManager.GetRolesAsync(getUserId);

			response.Success(userRole.ToArray());
			return response;
		}
	}
}
