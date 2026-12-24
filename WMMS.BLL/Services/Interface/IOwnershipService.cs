namespace WMMS.BLL.Services.Interface
{
	public interface IOwnershipService
	{
		Task<bool> CanAccessMarket(int marketId);
		Task<bool> CanAccessWareHouse(int wareHouseId);
		Task<bool> CanTransferToMarket(int wareHouseId, int marketId);
	}
}
