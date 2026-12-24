using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Runtime.InteropServices;
using WMMS.BLL.Model.DTO_s.StockTransferDTO_s;
using WMMS.BLL.Services.Interface;
using WMMS.Domain.Constants;

namespace WarehouseMarketManagementSystem_WMMS_.Controllers
{
	[Route("api/[controller]/[action]")]
	[ApiController]
	[Authorize]
	public class StockTransferController : ControllerBase
	{
		private readonly IStockTransferService stockTransferService;

		public StockTransferController(IStockTransferService stockTransferService)
		{
			this.stockTransferService = stockTransferService;
		}

		[HttpGet]
		[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.WareHouse}")]
		public async Task<IActionResult> GetWareHouseTransfer(int wareHouseId)
		{
			var result = await stockTransferService.GetWareHouseTransfer(wareHouseId);
			return StatusCode(result.StatusCode, result);
		}

		[HttpGet]
		[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Manager}")]
		public async Task<IActionResult> GetMarketTransfer(int marketId)
		{
			var result = await stockTransferService.GetMarketTransfer(marketId);
			return StatusCode(result.StatusCode, result);
		}

		[HttpPost]
		[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.WareHouse}")]
		public async Task<IActionResult> CreateStockTransfer(CreateStockTransferDTO createStockTransfer)
		{
			var result = await stockTransferService.CreateStockTransfer(createStockTransfer);
			return StatusCode(result.StatusCode, result);
		}

		[HttpPut]
		[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.WareHouse}")]
		public async Task<IActionResult> UpdateStockTransfer(UpdateStockTransfer updateStockTransfer)
		{
			var result = await stockTransferService.UpdateStockTransfer(updateStockTransfer);
			return StatusCode(result.StatusCode, result);
		}

		[HttpDelete]
		[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.WareHouse}")]
		public async Task<IActionResult> DeleteStockTransfer(int id)
		{
			var result = await stockTransferService.DeleteStockTransfer(id);
			return StatusCode(result.StatusCode, result);
		}
	}
}
