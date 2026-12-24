using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WMMS.BLL.Model.DTO_s.RegisterDTO_s;
using WMMS.BLL.Model.GenericResponseApi;
using WMMS.BLL.Services.Interface;
using WMMS.Domain.Entities;

namespace WMMS.BLL.Services.Implementation
{
	public class UserService : IUserService
	{
		private readonly UserManager<AppUser> userManager;
		private readonly IMapper mapper;

		public UserService(UserManager<AppUser> userManager, IMapper mapper)
		{
			this.userManager = userManager;
			this.mapper = mapper;
		}

		public async Task<GenericResponseApi<List<GetAllUserDTO>>> GetAllUser()
		{
			var response = new GenericResponseApi<List<GetAllUserDTO>>();

			var allRegisterUser = await userManager.Users.ToListAsync();

			if (allRegisterUser == null)
			{
				response.Failure("User not found", 404);
				return response;
			}

			var mapping = mapper.Map<List<GetAllUserDTO>>(allRegisterUser);

			response.Success(mapping);
			return response;

		}

		public async Task<GenericResponseApi<bool>> UserDelete(int id)
		{
			var response = new GenericResponseApi<bool>();

			var getUserId = await userManager.FindByIdAsync(id.ToString());
			if (getUserId == null)
			{
				response.Failure("Id not found", 404);
				return response;
			}

			await userManager.DeleteAsync(getUserId);

			response.Success(true);
			return response;

		}

		public async Task<GenericResponseApi<bool>> UserUpdate(UserUpdateDTO userUpdate)
		{
			var response = new GenericResponseApi<bool>();

			var getUserId = await userManager.FindByIdAsync(userUpdate.Id.ToString());

			if (getUserId == null)
			{
				response.Failure("Id not found", 404);
				return response;
			}

			var mapping = mapper.Map(userUpdate, getUserId);

			await userManager.UpdateAsync(mapping);

			response.Success(true);
			return response;

		}
	}
}
