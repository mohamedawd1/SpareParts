namespace SpareParts.Domain.Entities
{
    public class SaleInvoiceItem
    {
        public int Id { get; set; }
        public int SaleInvoiceId { get; set; }
        public int PartId { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }   // actual charged price
        public decimal BuyPriceAtSale { get; set; }   // snapshot for profit calc
        public decimal LineTotal { get; set; }   // UnitPrice * Quantity

        // Navigation
        public SaleInvoice SaleInvoice { get; set; } = null!;
        public Part Part { get; set; } = null!;
        public string  PartSource  { get; set; } = "Stock";

      public int?    MachineId   { get; set; }   // if source = Workshop
     public Machine? Machine    { get; set; }

    }

}