using System.ComponentModel.DataAnnotations;

namespace WMMS.Domain.Entities
{
	public abstract class Inventory : BaseEntity
	{
		private protected int quantity;

		public DateTime ArrivalDate { get; set; }

		public int ProductId { get; set; }
		public Product Product { get; set; }

		// Set by SQL Server on every change, so a save based on old stock is rejected.
		public byte[] RowVersion { get; private set; } = null!;

		protected int Quantity
		{
			get => quantity;
			set
			{
				if (value < 0)
				{
					throw new ValidationException("Quantity cannot be negative");
				}

				quantity = value;
			}
		}

		public bool HasEnough(int amount)
		{
			return quantity >= amount;
		}

		public void Increase(int amount)
		{
			CheckAmount(amount);
			Quantity += amount;
		}

		public void Decrease(int amount)
		{
			CheckAmount(amount);
			Quantity -= amount;
		}

		private static void CheckAmount(int amount)
		{
			if (amount <= 0)
			{
				throw new ValidationException("Quantity must be greater than zero");
			}
		}
	}
}
