namespace SpareParts.Domain.Entities
{
    public class MachineTransactionItem
    {
        public int Id { get; set; }
        public int MachineTransactionId { get; set; }
        public int PartId { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }

        // Navigation
        public MachineTransaction MachineTransaction { get; set; } = null!;
        public Part Part { get; set; } = null!;
    }

}