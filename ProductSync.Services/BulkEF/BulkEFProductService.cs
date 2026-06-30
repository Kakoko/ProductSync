using ProductSync.Data;
using ProductSync.Data.Entities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Z.EntityFramework.Extensions;

namespace ProductSync.Services.BulkEF
{
    public class BulkEFProductService
    {
        private readonly AppDbContext _context;

        public BulkEFProductService(AppDbContext context)
            => _context = context;


        // ── BULK INSERT ──────────────────────────────────────
        public async Task<BenchmarkResult> InsertProductsAsync(
            List<Product> products)
        {
            var sw = Stopwatch.StartNew();
            long memBefore = GC.GetTotalMemory(true);

            // ONE line replaces AddRange + SaveChanges
            // Uses SqlBulkCopy under the hood — single round trip
            await _context.BulkInsertAsync(products);

            sw.Stop();
            long memAfter = GC.GetTotalMemory(false);
            return new BenchmarkResult
            {
                Operation = "Insert",
                Approach = "EF Extensions (BulkInsert)",
                RecordCount = products.Count,
                ElapsedMs = sw.ElapsedMilliseconds,
                MemoryUsedBytes = Math.Max(0, memAfter - memBefore)
            };
        }

        // ── BULK UPDATE ──────────────────────────────────────

        public async Task<BenchmarkResult> UpdateProductsAsync(
            List<Product> updatedProducts)
        {
            var sw = Stopwatch.StartNew();
            long memBefore = GC.GetTotalMemory(true);

            // No fetch needed — pass disconnected objects directly
            // Matches by primary key, fires batched UPDATE
            await _context.BulkUpdateAsync(updatedProducts);

            sw.Stop();
            long memAfter = GC.GetTotalMemory(false);
            return new BenchmarkResult
            {
                Operation = "Update",
                Approach = "EF Extensions (BulkUpdate)",
                RecordCount = updatedProducts.Count,
                ElapsedMs = sw.ElapsedMilliseconds,
                MemoryUsedBytes = Math.Max(0, memAfter - memBefore)
            };
        }

        // ── BULK MERGE ───────────────────────────────────────

        public async Task<BenchmarkResult> MergeProductsAsync(
            List<Product> products)
        {
            var sw = Stopwatch.StartNew();
            long memBefore = GC.GetTotalMemory(true);

            // If SKU exists  → UPDATE
            // If SKU missing → INSERT
            // All in ONE SQL MERGE statement
            await _context.BulkMergeAsync(products, options =>
            {
                options.ColumnPrimaryKeyExpression
                    = p => new { p.SKU };
            });

            sw.Stop();
            long memAfter = GC.GetTotalMemory(false);
            return new BenchmarkResult
            {
                Operation = "Merge (Upsert)",
                Approach = "EF Extensions (BulkMerge by SKU)",
                RecordCount = products.Count,
                ElapsedMs = sw.ElapsedMilliseconds,
                MemoryUsedBytes = Math.Max(0, memAfter - memBefore)
            };


        }

        // ── DELETE FROM QUERY ────────────────────────────────

        public async Task<BenchmarkResult> DeleteInactiveProductsAsync()
        {
            var sw = Stopwatch.StartNew();
            long memBefore = GC.GetTotalMemory(true);

            int count = await _context.Products
                .CountAsync(p => !p.IsActive);

            // Translates directly to:
            // DELETE FROM Products WHERE IsActive = 0
            // Zero entities loaded into memory
            await _context.Products
                .Where(p => !p.IsActive)
                .DeleteFromQueryAsync();

            sw.Stop();
            long memAfter = GC.GetTotalMemory(false);
            return new BenchmarkResult
            {
                Operation = "Delete",
                Approach = "EF Extensions (DeleteFromQuery)",
                RecordCount = count,
                ElapsedMs = sw.ElapsedMilliseconds,
                MemoryUsedBytes = Math.Max(0, memAfter - memBefore)
            };
        }

        // ── INCLUDE GRAPH ────────────────────────────────────

        public async Task<BenchmarkResult>
            InsertProductsWithHistoryAsync(List<Product> products)
        {
            var sw = Stopwatch.StartNew();
            long memBefore = GC.GetTotalMemory(true);

            // IncludeGraph = traverse navigation properties
            // Bulk-inserts Products AND PriceHistory children
            // with correct foreign keys automatically resolved
            await _context.BulkInsertAsync(products, options =>
            {
                options.IncludeGraph = true;
            });

            sw.Stop();
            long memAfter = GC.GetTotalMemory(false);
            int totalChildren = products.Sum(p => p.PriceHistories.Count);
            return new BenchmarkResult
            {
                Operation =
                    $"Insert + Children ({totalChildren} history records)",
                Approach = "EF Extensions (BulkInsert + IncludeGraph)",
                RecordCount = products.Count,
                ElapsedMs = sw.ElapsedMilliseconds,
                MemoryUsedBytes = Math.Max(0, memAfter - memBefore)
            };
        }
    }

}
