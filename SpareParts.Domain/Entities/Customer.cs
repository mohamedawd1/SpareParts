namespace SpareParts.Domain.Entities
{
    public class Customer
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Notes { get; set; }
        public decimal OpeningBalance { get; set; }  
        public decimal TotalDebt { get; set; }
        public DateTime CreatedAt { get; set; }

        
        public ICollection<SaleInvoice> SaleInvoices { get; set; } = [];
        public ICollection<CustomerPayment> Payments { get; set; } = [];
        public ICollection<MachineTransaction> MachineTransactions { get; set; } = [];
        public ICollection<FuelInvoice> FuelInvoices { get; set; } = [];
    }

}