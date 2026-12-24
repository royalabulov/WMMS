using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WMMS.BLL.Services.Interface;
using WMMS.Domain.Constants;
using WMMS.Domain.Entities;
using WMMS.Domain.UnitOfWorkInterface;

namespace WMMS.BLL.Services.Implementation
{
	public class OwnershipService : IOwnershipService
	{
		private readonly IUnitOfWork unitOfWork;
		private readonly IHttpContextAccessor httpContextAccessor;

		public OwnershipService(IUnitOfWork unitOfWork, IHttpContextAccessor httpContextAccessor)
		{
			this.unitOfWork = unitOfWork;
			this.httpContextAccessor = httpContextAccessor;
		}

		public async Task<bool> CanAccessMarket(int marketId)
		{
			if (IsAdmin())
			{
				return true;
			}

			var userId = GetUserId();

			return userId != null && await unitOfWork
				.GetRepository<Market>()
				.GetAsQueryable()
				.AnyAsync(x => x.Id == marketId && x.AppUserId == userId);
		}

		public async Task<bool> CanAccessWareHouse(int wareHouseId)
		{
			if (IsAdmin())
			{
				return true;
			}

			var userId = GetUserId();

			return userId != null && await unitOfWork
				.GetRepository<WareHouse>()
				.GetAsQueryable()
				.AnyAsync(x => x.Id == wareHouseId && x.AppUserId == userId);
		}

		public async Task<bool> CanTransferToMarket(int wareHouseId, int marketId)
		{
			if (IsAdmin())
			{
				return true;
			}

			return await CanAccessWareHouse(wareHouseId) && await unitOfWork
				.GetRepository<Market>()
				.GetAsQueryable()
				.AnyAsync(x => x.Id == marketId && x.WareHouseId == wareHouseId);
		}

		private bool IsAdmin()
		{
			return httpContextAccessor.HttpContext?.User.IsInRole(RoleNames.Admin) == true;
		}

		private int? GetUserId()
		{
			var userId = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

			return int.TryParse(userId, out var id) ? id : null;
		}
	}
}
