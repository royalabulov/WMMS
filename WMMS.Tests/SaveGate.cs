using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using WMMS.Domain.Entities;

namespace WMMS.Tests
{
	// Holds back stock changes until two requests are ready to save,
	// so both have read the same stock before either one writes.
	public class SaveGate : SaveChangesInterceptor
	{
		private TaskCompletionSource? bothReady;
		private int waiting;

		public void Arm()
		{
			waiting = 0;
			bothReady = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		}

		public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
		{
			var changesStock = eventData.Context!.ChangeTracker
				.Entries<Inventory>()
				.Any(x => x.State is EntityState.Added or EntityState.Modified);

			if (bothReady != null && changesStock)
			{
				if (Interlocked.Increment(ref waiting) == 2)
				{
					bothReady.SetResult();
				}

				await bothReady.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
			}

			return result;
		}
	}
}
