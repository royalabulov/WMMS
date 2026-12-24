namespace WMMS.BLL.Services.Interface
{
	public interface ICurrentUserService
	{
		int? UserId { get; }
		bool IsInRole(string roleName);
	}
}
