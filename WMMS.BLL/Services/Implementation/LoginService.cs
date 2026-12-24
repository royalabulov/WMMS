using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WMMS.BLL.Model.DTO_s.JwtDTO_s;
using WMMS.BLL.Model.DTO_s.LoginDTO_s;
using WMMS.BLL.Model.GenericResponseApi;
using WMMS.BLL.Services.Interface;
using WMMS.Domain.Entities;

namespace WMMS.BLL.Services.Implementation
{
	public class LoginService : ILoginService
	{
		// The same for unknown and locked accounts, so it does not show which emails exist.
		private const string LoginFailed = "Invalid login attempt. Too many failed attempts lock the account for a while.";

		// Accounts share a fixed number of locks, so made-up emails cannot use up memory.
		private static readonly SemaphoreSlim[] accountLocks = Enumerable.Range(0, 1024).Select(_ => new SemaphoreSlim(1, 1)).ToArray();

		private readonly SignInManager<AppUser> signInManager;
		private readonly ITokenService tokenService;
		private readonly UserManager<AppUser> userManager;


		public LoginService(SignInManager<AppUser> signInManager, ITokenService tokenService, UserManager<AppUser> userManager)
		{
			this.signInManager = signInManager;
			this.tokenService = tokenService;
			this.userManager = userManager;
		}

		public async Task<GenericResponseApi<bool>> Logout()
		{
			var response = new GenericResponseApi<bool>();

			var user = signInManager.Context.User;
			if (user?.Identity?.IsAuthenticated != true)
			{
				response.Failure("No active session found. User is not logged in.", 400);
				return response;
			}

			var appUser = await userManager.GetUserAsync(user);

			if (appUser != null && !await tokenService.RevokeRefreshToken(appUser))
			{
				response.Failure("Logout failed. Please try again.", 500);
				return response;
			}

			await signInManager.SignOutAsync();
			response.Success(true);

			return response;
		}


		public async Task<GenericResponseApi<GenerateTokenResponse>> LoginWithRefreshTokenAsync(string refreshToken)
		{
			var response = new GenericResponseApi<GenerateTokenResponse>();
			AppUser user = await userManager.Users.FirstOrDefaultAsync(rf => rf.RefreshToken == refreshToken);

			try
			{

				if (user != null && user.ExpireTimeRFT > DateTime.UtcNow)
				{
					GenerateTokenResponse token = await tokenService.GenerateToken(user);
					await tokenService.UpdateRefreshToken(token.RefreshToken, user, token.ExpireDate.AddMinutes(15));

					response.Success(token);
				}
				else
				{
					response.Failure("Invalid or expired refresh token", 401);
				}
			}
			catch (Exception ex)
			{
				response.Failure($"Error during login with refresh token: {ex.Message}");
			}
			return response;

		}

		public Task<GenericResponseApi<GenerateTokenResponse>> Login(LoginCreateDTO login)
		{
			return OneAtATime(login.Email, () => CheckLogin(login));
		}

		public Task<GenericResponseApi<bool>> PasswordReset(PasswordResetDTO passwordReset)
		{
			return OneAtATime(passwordReset.Email, () => ChangePassword(passwordReset));
		}

		// Guesses sent at the same time would all read the same failure count and be counted as one.
		private async Task<T> OneAtATime<T>(string email, Func<Task<T>> action)
		{
			var index = (uint)userManager.NormalizeName(email).GetHashCode() % accountLocks.Length;
			var accountLock = accountLocks[index];

			await accountLock.WaitAsync();

			try
			{
				return await action();
			}
			finally
			{
				accountLock.Release();
			}
		}

		private async Task<GenericResponseApi<GenerateTokenResponse>> CheckLogin(LoginCreateDTO login)
		{
			var response = new GenericResponseApi<GenerateTokenResponse>();
			var user = await userManager.FindByNameAsync(login.Email);

			if (user == null)
			{
				response.Failure(LoginFailed, 401);
				return response;
			}

			SignInResult result = await signInManager.CheckPasswordSignInAsync(user, login.Password, lockoutOnFailure: true);

			if (result.Succeeded)
			{
				GenerateTokenResponse tokenResponse = await tokenService.GenerateToken(user);

				await tokenService.UpdateRefreshToken(tokenResponse.RefreshToken, user, tokenResponse.ExpireDate.AddMinutes(15));

				response.Success(tokenResponse);
				return response;
			}
			else
			{
				response.Failure(LoginFailed, 401);
				return response;
			}
		}


		private async Task<GenericResponseApi<bool>> ChangePassword(PasswordResetDTO passwordReset)
		{
			var response = new GenericResponseApi<bool>();

			AppUser user = await userManager.FindByEmailAsync(passwordReset.Email);

			if (user == null)
			{
				response.Failure("User not found", 404);
				return response;
			}

			// ChangePasswordAsync ignores the lockout, so without this check passwords could be guessed here.
			var passwordCheck = await signInManager.CheckPasswordSignInAsync(user, passwordReset.CurrentPassword, lockoutOnFailure: true);

			if (!passwordCheck.Succeeded)
			{
				response.Failure("Incorrect password. Too many failed attempts lock the account for a while.", 400);
				return response;
			}

			// Saved together with the new password. A rejected password saves nothing.
			user.RefreshToken = null;
			user.ExpireTimeRFT = null;

			var result = await userManager.ChangePasswordAsync(user, passwordReset.CurrentPassword, passwordReset.NewPassword);

			if (!result.Succeeded)
			{
				response.Failure(result.Errors.Select(x => x.Description).ToList(), 400);
				return response;
			}

			response.Success(true);
			return response;
		}
	}
}

