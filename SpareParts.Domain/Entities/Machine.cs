namespace SpareParts.Domain.Entities
{
    public class Machine
    {
        public int Id { get; set; }
        public int WorkshopId { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Balance { get; set; }
        public DateTime CreatedAt { get; set; }

        // Navigation
        public Workshop Workshop { get; set; } = null!;
        public ICollection<MachineTransaction> Transactions { get; set; } = [];
    }

}