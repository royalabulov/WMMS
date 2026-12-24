using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using WMMS.BLL.Services.Interface;

namespace WMMS.BLL.Services.Implementation
{
	public class CurrentUserService : ICurrentUserService
	{
		private readonly IHttpContextAccessor httpContextAccessor;

		public CurrentUserService(IHttpContextAccessor httpContextAccessor)
		{
			this.httpContextAccessor = httpContextAccessor;
		}

		public int? UserId
		{
			get
			{
				var userId = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

				return int.TryParse(userId, out var id) ? id : null;
			}
		}

		public bool IsInRole(string roleName)
		{
			return httpContextAccessor.HttpContext?.User.IsInRole(roleName) == true;
		}
	}
}
