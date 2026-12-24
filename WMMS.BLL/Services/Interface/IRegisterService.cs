using WMMS.BLL.Model.DTO_s.RegisterDTO_s;
using WMMS.BLL.Model.GenericResponseApi;

namespace WMMS.BLL.Services.Interface
{
	public interface IRegisterService
	{
		Task<GenericResponseApi<bool>> CreateMarketManager(CreateMarketManagerDTO createMarketManager);
		Task<GenericResponseApi<bool>> CreateStorekeeper(CreateStorekeeperDTO createStorekeeper);
	}
}
