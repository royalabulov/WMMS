using WMMS.BLL.Model.DTO_s.RegisterDTO_s;
using WMMS.BLL.Model.GenericResponseApi;

namespace WMMS.BLL.Services.Interface
{
	public interface IUserService
	{
		Task<GenericResponseApi<List<GetAllUserDTO>>> GetAllUser();
		Task<GenericResponseApi<bool>> UserUpdate(UserUpdateDTO userUpdate);
		Task<GenericResponseApi<bool>> UserDelete(int id);
	}
}
