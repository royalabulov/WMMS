using WMMS.BLL.Model.GenericResponseApi;

namespace WMMS.BLL.Services.Interface
{
	public interface IUserRoleService
	{
		Task<GenericResponseApi<bool>> AssignRoleToUserAsync(string id, string[] role);
		Task<GenericResponseApi<string[]>> GetRolesToUserAsync(string userIdOrName);
	}
}
