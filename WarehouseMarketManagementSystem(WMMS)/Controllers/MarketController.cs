using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WMMS.BLL.Model.DTO_s.MarketDTO_s;
using WMMS.BLL.Services.Interface;
using WMMS.Domain.Constants;

namespace WarehouseMarketManagementSystem_WMMS_.Controllers
{
	[Route("api/[controller]/[action]")]
	[ApiController]
	[Authorize]
	public class MarketController : ControllerBase
	{
		private readonly IMarketService marketService;

		public MarketController(IMarketService marketService)
        {
			this.marketService = marketService;
		}

		[HttpGet]
		public async Task<IActionResult> GetAllMarket()
		{
			var result = await marketService.GetAllMarket();
			return StatusCode(result.StatusCode, result);
		}

		[HttpPost]
		[Authorize(Roles = RoleNames.Manager)]
		public async Task<IActionResult> CreateMarket(CreateMarketDTO createMarket)
		{
			var result = await marketService.CreateMarket(createMarket);
			return StatusCode(result.StatusCode, result);
		}

		[HttpPut]
		[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
		public async Task<IActionResult> UpdateMarket(UpdateMarketDTO updateMarket)
		{
			var result = await marketService.UpdateMarket(updateMarket);
			return StatusCode(result.StatusCode, result);
		}

		[HttpDelete]
		[Authorize(Roles = RoleNames.Admin)]
		public async Task<IActionResult> DeleteMarket(int id)
		{
			var result = await marketService.DeleteMarket(id);
			return StatusCode(result.StatusCode, result);
		}
    }
}
