namespace WMMS.Domain.Entities
{
	public class MarketInventory : Inventory
	{
		public string ProductName { get; set; }
		public int ProductQuantity
		{
			get => Quantity;
			set => Quantity = value;
		}
		public decimal ProductPrice { get; set; }

		public int MarketId { get; set; }
		public Market Market { get; set; }
	}
}
