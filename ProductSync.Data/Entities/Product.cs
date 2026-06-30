using System;
using System.Collections.Generic;
using System.Text;

namespace ProductSync.Data.Entities
{
    public class Product
    {
        public int Id { get; set; }
        public string SKU { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation property — used in IncludeGraph demo later
        public ICollection<PriceHistory> PriceHistories { get; set; }
            = new List<PriceHistory>();

    }

}
