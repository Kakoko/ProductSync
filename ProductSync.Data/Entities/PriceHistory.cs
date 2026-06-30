namespace ProductSync.Data.Entities
{
    public class PriceHistory
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public decimal OldPrice { get; set; }
        public decimal NewPrice { get; set; }
        public string ChangedBy { get; set; } = "System";
        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

        // Navigation property back to parent
        public Product Product { get; set; } = null!;
    }

}
