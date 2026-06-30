using ProductSync.Data;
using ProductSync.Data.Entities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace ProductSync.Services.RawEF
{
    public class RawEFProductService
    {
        private readonly AppDbContext _context;

        public RawEFProductService(AppDbContext context)
            => _context = context;

        // ── INSERT ───────────────────────────────────────────

        public async Task<BenchmarkResult> InsertProductsAsync(
            List<Product> products)
        {
            var sw = Stopwatch.StartNew();
            long memBefore = GC.GetTotalMemory(true);

            // Standard EF — each entity enters the change tracker
            // SaveChanges fires ONE INSERT per entity
            await _context.Products.AddRangeAsync(products);
            await _context.SaveChangesAsync();

            sw.Stop();
            long memAfter = GC.GetTotalMemory(false);

            return new BenchmarkResult
            {
                Operation = "Insert",
                Approach = "Raw EF (AddRange + SaveChanges)",
                RecordCount = products.Count,
                ElapsedMs = sw.ElapsedMilliseconds,
                MemoryUsedBytes = Math.Max(0, memAfter - memBefore)
            };
        }

        // ── UPDATE ───────────────────────────────────────────

        public async Task<BenchmarkResult> UpdateProductsAsync(
            List<Product> updatedProducts)
        {
            var sw = Stopwatch.StartNew();
            long memBefore = GC.GetTotalMemory(true);

            // MUST fetch first — EF needs entities in the change tracker
            var skus = updatedProducts.Select(p => p.SKU).ToList();
            var existing = await _context.Products
                .Where(p => skus.Contains(p.SKU))
                .ToListAsync();

            foreach (var e in existing)
            {
                var u = updatedProducts.First(p => p.SKU == e.SKU);
                e.Price = u.Price;
                e.Stock = u.Stock;
                e.LastUpdated = u.LastUpdated;
            }
            await _context.SaveChangesAsync();

            sw.Stop();
            long memAfter = GC.GetTotalMemory(false);
            return new BenchmarkResult
            {
                Operation = "Update",
                Approach = "Raw EF (Fetch → Modify → SaveChanges)",
                RecordCount = updatedProducts.Count,
                ElapsedMs = sw.ElapsedMilliseconds,
                MemoryUsedBytes = Math.Max(0, memAfter - memBefore)
            };
        }

        // ── MERGE ────────────────────────────────────────────

        public async Task<BenchmarkResult> MergeProductsAsync(
            List<Product> products)
        {
            var sw = Stopwatch.StartNew();
            long memBefore = GC.GetTotalMemory(true);

            var incomingSkus = products.Select(p => p.SKU).ToList();

            // Step 1: which SKUs already exist?
            var existingSkus = await _context.Products
                .Where(p => incomingSkus.Contains(p.SKU))
                .Select(p => p.SKU)
                .ToHashSetAsync();

            var toInsert = products
                .Where(p => !existingSkus.Contains(p.SKU)).ToList();
            var toUpdate = products
                .Where(p => existingSkus.Contains(p.SKU)).ToList();

            // Step 2: insert new ones
            if (toInsert.Count > 0)
                await _context.Products.AddRangeAsync(toInsert);

            // Step 3: fetch and update existing ones
            if (toUpdate.Count > 0)
            {
                var updateSkus = toUpdate.Select(p => p.SKU).ToList();
                var fetched = await _context.Products
                    .Where(p => updateSkus.Contains(p.SKU))
                    .ToListAsync();
                foreach (var e in fetched)
                {
                    var u = toUpdate.First(p => p.SKU == e.SKU);
                    e.Price = u.Price;
                    e.Stock = u.Stock;
                    e.LastUpdated = DateTime.UtcNow;
                }
            }
            await _context.SaveChangesAsync();

            sw.Stop();
            long memAfter = GC.GetTotalMemory(false);
            return new BenchmarkResult
            {
                Operation = "Merge (Upsert)",
                Approach = "Raw EF (Manual Check → Insert/Update)",
                RecordCount = products.Count,
                ElapsedMs = sw.ElapsedMilliseconds,
                MemoryUsedBytes = Math.Max(0, memAfter - memBefore)
            };
        }

        // ── DELETE ───────────────────────────────────────────

        public async Task<BenchmarkResult> DeleteInactiveProductsAsync()
        {
            var sw = Stopwatch.StartNew();
            long memBefore = GC.GetTotalMemory(true);

            // Must load into memory BEFORE deleting
            var inactive = await _context.Products
                .Where(p => !p.IsActive)
                .ToListAsync();
            _context.Products.RemoveRange(inactive);
            await _context.SaveChangesAsync();

            sw.Stop();
            long memAfter = GC.GetTotalMemory(false);
            return new BenchmarkResult
            {
                Operation = "Delete",
                Approach = "Raw EF (Fetch → RemoveRange → SaveChanges)",
                RecordCount = inactive.Count,
                ElapsedMs = sw.ElapsedMilliseconds,
                MemoryUsedBytes = Math.Max(0, memAfter - memBefore)
            };
        }

        // ── INSERT WITH CHILDREN ─────────────────────────────

        public async Task<BenchmarkResult>
            InsertProductsWithHistoryAsync(List<Product> products)
        {
            var sw = Stopwatch.StartNew();
            long memBefore = GC.GetTotalMemory(true);

            // EF tracks parent + ALL children in memory simultaneously
            await _context.Products.AddRangeAsync(products);
            await _context.SaveChangesAsync();

            sw.Stop();
            long memAfter = GC.GetTotalMemory(false);
            int totalChildren = products.Sum(p => p.PriceHistories.Count);
            return new BenchmarkResult
            {
                Operation =
                    $"Insert + Children ({totalChildren} history records)",
                Approach = "Raw EF (AddRange with navigation)",
                RecordCount = products.Count,
                ElapsedMs = sw.ElapsedMilliseconds,
                MemoryUsedBytes = Math.Max(0, memAfter - memBefore)
            };
        }

    }

}
