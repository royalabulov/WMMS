namespace WMMS.Domain.Exceptions
{
	public class RecordConflictException : Exception
	{
		public RecordConflictException(string message, Exception innerException)
			: base(message, innerException)
		{
		}
	}
}
