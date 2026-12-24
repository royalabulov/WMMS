using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WMMS.DAL.Context;

namespace WMMS.Tests
{
	// Runs the API on a throwaway SQL Server database that is deleted afterwards.
	// Set WMMS_TEST_SQL to use a server other than LocalDB.
	public class SqlServerApiFactory : ApiFactory
	{
		private const string DefaultServer = @"Data Source=(localdb)\MSSQLLocalDB;Integrated Security=True;TrustServerCertificate=True;";

		private readonly string connectionString;

		public SaveGate SaveGate { get; } = new();

		public SqlServerApiFactory()
		{
			var server = Environment.GetEnvironmentVariable("WMMS_TEST_SQL") ?? DefaultServer;

			connectionString = new SqlConnectionStringBuilder(server)
			{
				InitialCatalog = $"WMMS_Test_{Guid.NewGuid():N}"
			}.ConnectionString;

			using var context = CreateContext();
			context.Database.Migrate();
		}

		public AppDBContext CreateContext()
		{
			return new AppDBContext(new DbContextOptionsBuilder<AppDBContext>().UseSqlServer(connectionString).Options);
		}

		protected override void ConfigureDatabase(DbContextOptionsBuilder options)
		{
			options.UseSqlServer(connectionString).AddInterceptors(SaveGate);
		}

		protected override void Dispose(bool disposing)
		{
			base.Dispose(disposing);

			if (disposing)
			{
				using var context = CreateContext();
				context.Database.EnsureDeleted();
			}
		}
	}
}
