namespace SpareParts.Domain.Entities
{
    public class FuelState
    {
        public int Id { get; set; }   // always 1
        public decimal StockLiters { get; set; }
        public decimal BuyPrice { get; set; }
        public decimal SellPrice { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}