using System;
using System.Collections.Generic;
using System.Text;

namespace SpareParts.Domain.Entities
{

    public class SaleReturn
    {
        public int Id { get; set; }
        public int SaleInvoiceId { get; set; }
        public string ReturnType { get; set; } = "Partial"; // Full | Partial
        public decimal TotalRefund { get; set; }
        public string? Reason { get; set; }
        public DateTime CreatedAt { get; set; }

        // Navigation
        public SaleInvoice SaleInvoice { get; set; } = null!;
        public ICollection<SaleReturnItem> Items { get; set; } = [];
    }

    public class SaleReturnItem
    {
        public int Id { get; set; }
        public int SaleReturnId { get; set; }
        public int PartId { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }

        // Navigation
        public SaleReturn SaleReturn { get; set; } = null!;
        public Part Part { get; set; } = null!;
    }
}
