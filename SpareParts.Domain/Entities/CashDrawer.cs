namespace SpareParts.Domain.Entities
{
    public class CashDrawer
    {
        public int Id { get; set; }   // always 1
        public decimal Balance { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

}