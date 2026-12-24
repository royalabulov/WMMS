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

		// 0 means the market has not set its own price.
		public decimal ProductPrice { get; set; }

		public int MarketId { get; set; }
		public Market Market { get; set; }

		public decimal GetSalePrice(Product product)
		{
			return ProductPrice > 0 ? ProductPrice : product.Price;
		}
	}
}
