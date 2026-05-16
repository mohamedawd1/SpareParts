namespace SpareParts.Domain.Entities
{
    public class DrawerTransaction
    {
        public int Id { get; set; }
        public string TxType { get; set; } = string.Empty;
        // Deposit | Withdraw | Sale | SupplierPayment | MachinePayment | FuelSale | FuelStock
        public decimal Amount { get; set; }
        public decimal BalanceAfter { get; set; }
        public string? Note { get; set; }
        public int? SaleInvoiceId { get; set; }
        public int? SupplierTransactionId { get; set; }
        public int? MachineTransactionId { get; set; }
        public DateTime CreatedAt { get; set; }

        // Navigation
        public SaleInvoice? SaleInvoice { get; set; }
        public SupplierTransaction? SupplierTransaction { get; set; }
        public MachineTransaction? MachineTransaction { get; set; }
    }

}