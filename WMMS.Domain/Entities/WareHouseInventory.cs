using System.ComponentModel.DataAnnotations;

namespace WMMS.Domain.Entities
{
	public class WareHouseInventory : BaseEntity
	{
		private int wareHouseQuantity;

		public int WareHouseQuantity
		{
			get => wareHouseQuantity;
			set
			{
				if (value < 0)
				{
					throw new ValidationException("Quantity cannot be negative");
				}

				wareHouseQuantity = value;
			}
		}
		public DateTime ArrivalDate { get; set; }


		public int ProductId { get; set; }
		public Product Product { get; set; }
		public int WareHouseId { get; set; }
		public WareHouse WareHouse { get; set; }

	}
}
