namespace WMMS.Domain.Exceptions
{
	public class StockConflictException : Exception
	{
		public StockConflictException(Exception innerException)
			: base("The stock was changed by another request. Please try again.", innerException)
		{
		}
	}
}
