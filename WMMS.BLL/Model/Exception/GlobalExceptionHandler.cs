using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using WMMS.Domain.Exceptions;

namespace WMMS.BLL.Model.Exception
{
	public class GlobalExceptionHandler : IExceptionFilter
	{
		private readonly ILogger<GlobalExceptionHandler> logger;

		public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
		{
			this.logger = logger;
		}

		public void OnException(ExceptionContext context)
		{
			var statusCode = context.Exception switch
			{
				ValidationException => StatusCodes.Status400BadRequest,

				UnauthorizedAccessException => StatusCodes.Status401Unauthorized,

				StockConflictException or RecordConflictException => StatusCodes.Status409Conflict,

				_ => StatusCodes.Status500InternalServerError
			};

			var result = new
			{
				error = statusCode == StatusCodes.Status500InternalServerError
				? "An unexpected error occurred. Please try again later."
				: context.Exception.Message
			};

			if (statusCode == StatusCodes.Status500InternalServerError)
			{
				logger.LogError(context.Exception, "An unexpected error occurred: {ErrorMessage}", context.Exception.Message);
			}
			else
			{
				logger.LogWarning("Handled exception: {ErrorMessage}", context.Exception.Message);
			}

			context.Result = new ObjectResult(result)
			{
				StatusCode = statusCode
			};
			context.ExceptionHandled = true;
		}
	}
}
