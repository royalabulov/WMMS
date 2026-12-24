using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WMMS.DAL.Context;
using WMMS.DAL.Repositories;
using WMMS.Domain.Entities;
using WMMS.Domain.Exceptions;
using WMMS.Domain.RepositoryInterface;
using WMMS.Domain.UnitOfWorkInterface;

namespace WMMS.DAL.UnitOfWorkImplmentation
{
	public class UnitOfWork : IUnitOfWork
	{
		private readonly AppDBContext context;
		private Dictionary<Type, object> repositories;

		public UnitOfWork(AppDBContext context)
		{
			this.context = context;
			repositories = new Dictionary<Type, object>();
		}


		public async Task<int> Commit()
		{
			try
			{
				return await context.SaveChangesAsync();
			}
			catch (DbUpdateException ex) when (IsStockConflict(ex))
			{
				throw new StockConflictException(ex);
			}
			catch (DbUpdateConcurrencyException ex)
			{
				throw new RecordConflictException("This record was changed or deleted by another request.", ex);
			}
			catch (DbUpdateException ex) when (IsDuplicate(ex))
			{
				throw new RecordConflictException("This conflicts with an existing record. An account can own one warehouse or one market, and a warehouse supplies one market.", ex);
			}
			catch (DbUpdateException ex) when (IsDeleteOfUsedRecord(ex))
			{
				throw new RecordConflictException("This record is still used by other records and cannot be deleted.", ex);
			}
		}

		private static bool IsStockConflict(DbUpdateException exception)
		{
			if (!exception.Entries.Any(x => x.Entity is Inventory))
			{
				return false;
			}

			return exception is DbUpdateConcurrencyException || IsDuplicate(exception);
		}

		// 2601 and 2627: SQL Server rejected a duplicate row
		private static bool IsDuplicate(DbUpdateException exception)
		{
			return exception.InnerException is SqlException { Number: 2601 or 2627 };
		}

		// 547: SQL Server found other rows that point to this one
		private static bool IsDeleteOfUsedRecord(DbUpdateException exception)
		{
			return exception.InnerException is SqlException { Number: 547 }
				&& exception.Entries.Any(x => x.State == EntityState.Deleted);
		}

		public void Dispose()
		{
			context.Dispose();
		}

		public IGenericRepository<T> GetRepository<T>() where T : BaseEntity
		{
			if (repositories.ContainsKey(typeof(T)))
			{
				return (IGenericRepository<T>)repositories[typeof(T)];
			}

			IGenericRepository<T> repository = new GenericRepository<T>(context);
			repositories.Add(typeof(T), repository);
			return repository;
		}
	}
}
