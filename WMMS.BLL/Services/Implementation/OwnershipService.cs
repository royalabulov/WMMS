using Microsoft.EntityFrameworkCore;
using WMMS.BLL.Services.Interface;
using WMMS.Domain.Constants;
using WMMS.Domain.Entities;
using WMMS.Domain.UnitOfWorkInterface;

namespace WMMS.BLL.Services.Implementation
{
	public class OwnershipService : IOwnershipService
	{
		private readonly IUnitOfWork unitOfWork;
		private readonly ICurrentUserService currentUserService;

		public OwnershipService(IUnitOfWork unitOfWork, ICurrentUserService currentUserService)
		{
			this.unitOfWork = unitOfWork;
			this.currentUserService = currentUserService;
		}

		public async Task<bool> CanAccessMarket(int marketId)
		{
			if (IsAdmin())
			{
				return true;
			}

			var userId = currentUserService.UserId;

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

			var userId = currentUserService.UserId;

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
			return currentUserService.IsInRole(RoleNames.Admin);
		}
	}
}
