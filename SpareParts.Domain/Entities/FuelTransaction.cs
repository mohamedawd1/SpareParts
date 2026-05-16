namespace SpareParts.Domain.Entities
{
    public class FuelTransaction
    {
        public int Id { get; set; }
        public string TxType { get; set; } = string.Empty; // Sale | StockAdd | PriceUpdate
        public decimal Liters { get; set; }
        public decimal Amount { get; set; }
        public decimal Profit { get; set; }
        public decimal BuyPrice { get; set; }   // snapshot
        public decimal SellPrice { get; set; }   // snapshot
        public DateTime CreatedAt { get; set; }
    }
}