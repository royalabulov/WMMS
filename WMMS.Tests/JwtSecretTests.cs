using Xunit;
namespace WMMS.Tests
{
	public class JwtSecretTests
	{
		[Theory]
		[InlineData("")]
		[InlineData("too-short")]
		public void AppDoesNotStartWithoutStrongJwtSecret(string secret)
		{
			using var factory = new ApiFactory(secret);

			var error = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

			Assert.Contains("AppSettings:Secret", error.Message);
		}
	}
}
