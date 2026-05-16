namespace SpareParts.Domain.Entities
{
    public class MachineTransaction
    {
        public int Id { get; set; }
        public int MachineId { get; set; }
        public string TxType { get; set; } = string.Empty;
        // TakeParts | ReturnParts | PaymentCash | PaymentCredit
        public decimal Amount { get; set; }
        public decimal RunningBalance { get; set; }
        public int? CustomerId { get; set; }   // PaymentCredit only
        public string? Description { get; set; }   // auto-generated summary
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }

        // Navigation
        public Machine Machine { get; set; } = null!;
        public Customer? Customer { get; set; }
        public ICollection<MachineTransactionItem> Items { get; set; } = [];
    }

}