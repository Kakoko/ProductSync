using ProductSync.Data.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ProductSync.Data
{
    public class DataSeeder
    {
        private static readonly string[] Categories =
        [
            "Electronics", "Clothing", "Home & Kitchen",
            "Sports & Outdoors", "Books", "Toys & Games",
            "Health & Beauty", "Automotive", "Garden",
            "Office Supplies"
        ];

        private static readonly string[] Adjectives =
        [
            "Premium", "Ultra", "Pro", "Elite", "Smart",
        "Advanced", "Classic", "Essential", "Compact", "Deluxe"
        ];

        private static readonly string[] Nouns =
        [
            "Gadget", "Device", "Tool", "Kit", "Bundle",
        "Set", "System", "Pack", "Unit", "Module"
        ];


        public static List<Product> GenerateProducts(
            int count, int startIndex = 1)
        {
            var random = new Random(42);
            var products = new List<Product>(count);

            for (int i = startIndex; i < startIndex + count; i++)
            {
                var category = Categories[random.Next(Categories.Length)];
                var adj = Adjectives[random.Next(Adjectives.Length)];
                var noun = Nouns[random.Next(Nouns.Length)];

                products.Add(new Product
                {
                    SKU = $"SKU-{i:D6}",
                    Name = $"{adj} {noun} {i}",
                    Category = category,
                    Price = Math.Round(
                        (decimal)(random.NextDouble() * 500 + 5), 2),
                    Stock = random.Next(0, 1000),
                    IsActive = random.Next(0, 10) > 1,
                    LastUpdated = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                });
            }
            return products;
        }

        public static List<Product> GenerateUpdatedProducts(
            List<Product> existing)
        {
            var random = new Random(99);
            return existing.Select(p => new Product
            {
                Id = p.Id,
                SKU = p.SKU,
                Name = p.Name,
                Category = p.Category,
                Price = Math.Round(
                    p.Price * (decimal)(0.8 + random.NextDouble() * 0.4), 2),
                Stock = random.Next(0, 1000),
                IsActive = p.IsActive,
                LastUpdated = DateTime.UtcNow,
                CreatedAt = p.CreatedAt
            }).ToList();
        }

        // Mixed batch: half updates + half new inserts (for BulkMerge)
        public static List<Product> GenerateMixedBatch(
            List<Product> existing, int newCount)
        {
            var random = new Random(77);
            var mixed = new List<Product>();
            int maxSku = existing.Max(p =>
                int.Parse(p.SKU.Replace("SKU-", "")));

            foreach (var p in existing.Take(existing.Count / 2))
                mixed.Add(new Product
                {
                    SKU = p.SKU,
                    Price = Math.Round(p.Price * 1.1m, 2),
                    Name = p.Name,
                    Category = p.Category,
                    Stock = p.Stock,
                    IsActive = p.IsActive,
                    LastUpdated = DateTime.UtcNow,
                    CreatedAt = p.CreatedAt
                });

            for (int i = 1; i <= newCount; i++)
                mixed.Add(new Product
                {
                    SKU = $"SKU-{(maxSku + i):D6}",
                    Name = $"New Arrival {i}",
                    Category = Categories[random.Next(Categories.Length)],
                    Price = Math.Round(
                        (decimal)(random.NextDouble() * 300 + 10), 2),
                    Stock = random.Next(10, 500),
                    IsActive = true,
                    LastUpdated = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                });
            return mixed;
        }

        // Products WITH PriceHistory children (for IncludeGraph demo)
        public static List<Product> GenerateProductsWithHistory(
            int count, int startIndex = 1)
        {
            var products = GenerateProducts(count, startIndex);
            var random = new Random(55);

            foreach (var product in products)
            {
                int historyCount = random.Next(1, 4);
                decimal price = product.Price;

                for (int h = 0; h < historyCount; h++)
                {
                    decimal oldPrice = Math.Round(
                        price * (decimal)(0.85 + random.NextDouble() * 0.3), 2);
                    product.PriceHistories.Add(new PriceHistory
                    {
                        OldPrice = oldPrice,
                        NewPrice = price,
                        ChangedBy = "DataSeed",
                        ChangedAt = DateTime.UtcNow.AddDays(
                            -random.Next(1, 365))
                    });
                    price = oldPrice;
                }
            }
            return products;
        }

    }

}
