namespace WMMS.Domain.Entities
{
	public class Product : BaseEntity
	{
		public string ProductName { get; set; }
		public decimal Price { get; set; }
		public DateTime CreateDate { get; set; }

		// Left empty (0001-01-01) for products that do not expire.
		public DateTime ExpireDate { get; set; }



		public ICollection<Sale> Sales { get; set; }
		public ICollection<WareHouseInventory> WareHouseInventories { get; set; }
		public ICollection<StockTransfer> StockTransfer { get; set; }
		public ICollection<MarketInventory> MarketInventory { get; set; }

		public bool IsExpiredOn(DateTime date)
		{
			return ExpireDate != default && ExpireDate.Date < date.Date;
		}
	}

	
}
