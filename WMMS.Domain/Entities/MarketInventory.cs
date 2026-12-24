using System.ComponentModel.DataAnnotations;

namespace WMMS.Domain.Entities
{
	public class MarketInventory : BaseEntity
	{
		private int productQuantity;

		public string ProductName { get; set; }
		public int ProductQuantity
		{
			get => productQuantity;
			set
			{
				if (value < 0)
				{
					throw new ValidationException("Quantity cannot be negative");
				}

				productQuantity = value;
			}
		}
		public decimal ProductPrice { get; set; }
		public DateTime ArrivalDate { get; set; }

		public int ProductId { get; set; }
		public Product Product { get; set; }

		public int MarketId { get; set; }
		public Market Market { get; set; }
	}
}
