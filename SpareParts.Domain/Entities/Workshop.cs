namespace SpareParts.Domain.Entities
{
    public class Workshop
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }

        // Navigation
        public ICollection<Machine> Machines { get; set; } = [];
    }
}