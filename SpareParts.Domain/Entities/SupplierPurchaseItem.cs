namespace SpareParts.Domain.Entities
{
    
    public class SupplierPurchaseItem
    {
        public int Id { get; set; }
        public int SupplierTransactionId { get; set; }
        public int PartId { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }

        // Navigation
        public SupplierTransaction SupplierTransaction { get; set; } = null!;
        public Part Part { get; set; } = null!;
    }

}