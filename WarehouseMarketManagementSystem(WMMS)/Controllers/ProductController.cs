using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WMMS.BLL.Model.DTO_s.ProductDTO_s;
using WMMS.BLL.Services.Interface;
using WMMS.Domain.Constants;

namespace WarehouseMarketManagementSystem_WMMS_.Controllers
{
	[Route("api/[controller]/[action]")]
	[ApiController]
	[Authorize]
	public class ProductController : ControllerBase
	{
		private readonly IProductService productService;

		public ProductController(IProductService productService)
		{
			this.productService = productService;
		}

		[HttpGet]
		public async Task<IActionResult> GetAllProduct()
		{
			var result = await productService.GetAllProduct();
			return StatusCode(result.StatusCode, result);
		}

		[HttpPost]
		[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.WareHouse}")]
		public async Task<IActionResult> CreateProduct(CreateProductDTO createProduct)
		{
			var reult = await productService.CreateProduct(createProduct);
			return StatusCode(reult.StatusCode, reult);
		}

		[HttpPut]
		[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.WareHouse}")]
		public async Task<IActionResult> UpdateProduct(UpdateProductDTO updateProduct)
		{
			var result = await productService.UpdateProduct(updateProduct);
			return StatusCode(result.StatusCode, result);
		}

		[HttpDelete]
		[Authorize(Roles = RoleNames.Admin)]
		public async Task<IActionResult> DeleteProduct(int id)
		{
			var result = await productService.DeleteProduct(id);
			return StatusCode(result.StatusCode, result);
		}
	}
}
