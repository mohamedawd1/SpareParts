namespace SpareParts.Domain.Entities
{
    public class Supplier
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Notes { get; set; }
        public decimal Balance { get; set; }   // owed TO supplier
        public DateTime CreatedAt { get; set; }

        // Navigation
        public ICollection<SupplierTransaction> Transactions { get; set; } = [];
    }

}