using Microsoft.Extensions.DependencyInjection;
using WMMS.BLL.Mappers;
using WMMS.BLL.Services.Implementation;
using WMMS.BLL.Services.Interface;

namespace WMMS.BLL
{
	public static class BusinessLogicDependencyInjection
	{
		public static void BusinessLogicInjection(this IServiceCollection services)
		{
			services.AddAutoMapper(typeof(IMapperNavigate));

			services.AddScoped<IAppRoleService, AppRoleService>();
			services.AddScoped<IMarketService, MarketService>();
			services.AddScoped<IProductService, ProductService>();
			services.AddScoped<IRegisterService, RegisterService>();
			services.AddScoped<IUserService, UserService>();
			services.AddScoped<IUserRoleService, UserRoleService>();
			services.AddScoped<ISaleService, SaleService>();
			services.AddScoped<IStockTransferService, StockTransferService>();
			services.AddScoped<IWareHouseService, WareHouseService>();
			services.AddScoped<IWareHouseInventoryService, WareHouseInventoryService>();
			services.AddScoped<IMarketInventoryService, MarketInventoryService>();
			services.AddScoped<ILoginService, LoginService>();
			services.AddScoped<ITokenService, TokenService>();
			services.AddScoped<IRoleSeedService, RoleSeedService>();
			services.AddScoped<IOwnershipService, OwnershipService>();
			services.AddScoped<ICurrentUserService, CurrentUserService>();
			services.AddScoped<IStockMovementService, StockMovementService>();
		} 
	}
}
