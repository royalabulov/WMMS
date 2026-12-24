using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WMMS.BLL.Model.DTO_s.RegisterDTO_s;
using WMMS.BLL.Services.Interface;
using WMMS.Domain.Constants;

namespace WarehouseMarketManagementSystem_WMMS_.Controllers
{
	[Route("api/[controller]/[action]")]
	[ApiController]
	[Authorize(Roles = RoleNames.Admin)]
	public class RegisterController : ControllerBase
	{
		private readonly IRegisterService registerService;
		private readonly IUserService userService;
		private readonly IUserRoleService userRoleService;

		public RegisterController(IRegisterService registerService, IUserService userService, IUserRoleService userRoleService)
		{
			this.registerService = registerService;
			this.userService = userService;
			this.userRoleService = userRoleService;
		}

		[HttpGet]
		public async Task<IActionResult> GetAllUser()
		{
			var result = await userService.GetAllUser();
			return StatusCode(result.StatusCode, result);
		}

		[HttpGet]
		public async Task<IActionResult> GetRolesToUserAsync(string id)
		{
			var result = await userRoleService.GetRolesToUserAsync(id);
			return StatusCode(result.StatusCode, result);
		}

		[HttpPost]
		public async Task<IActionResult> CreateStorekeeper(CreateStorekeeperDTO createStorekeeperDTO)
		{
			var result = await registerService.CreateStorekeeper(createStorekeeperDTO);
			return StatusCode(result.StatusCode, result);
		}

		[HttpPost]
		public async Task<IActionResult> CreateMarketManager(CreateMarketManagerDTO createMarketManagerDTO)
		{
			var result = await registerService.CreateMarketManager(createMarketManagerDTO);
			return StatusCode(result.StatusCode, result);
		}

		[HttpPost]
		public async Task<IActionResult> AssignRoleToUserAsync(string Id, string[] roles)
		{
			var result = await userRoleService.AssignRoleToUserAsync($"{Id}", roles);
			return StatusCode(result.StatusCode, result);
		}

	}
}
