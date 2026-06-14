using System;
using System.Collections.Generic;
using System.Text;

namespace SpareParts.Domain.Entities
{
    public class FuelInvoice
    {
        public int Id { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public decimal Liters { get; set; }
        public decimal Amount { get; set; }
        public decimal Profit { get; set; }
        public decimal BuyPrice { get; set; }
        public decimal SellPrice { get; set; }
        public string SaleType { get; set; } = "Cash";   
        public int? CustomerId { get; set; }              
        public bool IsRefunded { get; set; }
        public decimal RefundedLiters { get; set; }
        public DateTime CreatedAt { get; set; }

        // Navigation
        public Customer? Customer { get; set; }                  
    }
}
