namespace SpareParts.Domain.Entities
{
    public class SupplierTransaction
    {
        public int Id { get; set; }
        public int SupplierId { get; set; }
        public string TxType { get; set; } = string.Empty; // Purchase | Payment
        public decimal Amount { get; set; }
        public decimal RunningBalance { get; set; }
        public string? Note { get; set; }
        public DateTime CreatedAt { get; set; }

        // Navigation
        public Supplier Supplier { get; set; } = null!;
        public ICollection<SupplierPurchaseItem> PurchaseItems { get; set; } = [];
    }
}