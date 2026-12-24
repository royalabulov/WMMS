namespace WMMS.Domain.Entities
{
	public class WareHouseInventory : Inventory
	{
		public int WareHouseQuantity
		{
			get => Quantity;
			set => Quantity = value;
		}

		public int WareHouseId { get; set; }
		public WareHouse WareHouse { get; set; }

	}
}
