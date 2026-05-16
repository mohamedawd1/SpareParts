namespace SpareParts.Domain.Entities
{
    public class SaleInvoice
    {
        public int Id { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public int? CustomerId { get; set; }
        public string SaleType { get; set; } = string.Empty; // Cash | Credit
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal Remaining { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }

        // Navigation
        public Customer? Customer { get; set; }
        public ICollection<SaleInvoiceItem> Items { get; set; } = [];
    }

}