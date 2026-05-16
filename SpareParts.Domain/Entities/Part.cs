
namespace SpareParts.Domain.Entities
{
    public class Part
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal BuyPrice { get; set; }
        public decimal SellPrice { get; set; }
        public int Quantity { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        // Navigation
        public ICollection<SaleInvoiceItem> SaleInvoiceItems { get; set; } = [];
        public ICollection<SupplierPurchaseItem> SupplierPurchaseItems { get; set; } = [];
        public ICollection<MachineTransactionItem> MachineTransactionItems { get; set; } = [];
    }
}


