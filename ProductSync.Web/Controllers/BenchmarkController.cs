using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductSync.Data;
using ProductSync.Services.BulkEF;
using ProductSync.Services.RawEF;
using ProductSync.Web.Models.ViewModels;

namespace ProductSync.Web.Controllers
{
    public class BenchmarkController : Controller
    {
        private readonly AppDbContext _context;
        private readonly RawEFProductService _rawEF;
        private readonly BulkEFProductService _bulkEF;
        private const int DefaultBatch = 10_000;

        public BenchmarkController(AppDbContext context,
            RawEFProductService rawEF,
            BulkEFProductService bulkEF)
        {
            _context = context;
            _rawEF = rawEF;
            _bulkEF = bulkEF;
        }

        public IActionResult Index() => View();

        [HttpPost]
        public async Task<IActionResult> RunInsert(
            int recordCount = DefaultBatch)
        {
            var vm = new BenchmarkViewModel
            {
                PageTitle =
                    "Benchmark: BulkInsert vs AddRange + SaveChanges",
                Description =
                    $"Inserting {recordCount:N0} products into LocalDB."
            };
            try
            {
                await _context.PriceHistories.ExecuteDeleteAsync();
                await _context.Products.ExecuteDeleteAsync();

                // Raw EF run
                var forRaw =
                    ProductSync.Data.DataSeeder
                        .GenerateProducts(recordCount);
                vm.RawEFResult =
                    await _rawEF.InsertProductsAsync(forRaw);
                await _context.Products.ExecuteDeleteAsync();

                // EF Extensions run
                var forBulk =
                    ProductSync.Data.DataSeeder
                        .GenerateProducts(recordCount);
                vm.BulkEFResult =
                    await _bulkEF.InsertProductsAsync(forBulk);
            }
            catch (Exception ex)
            { vm.ErrorMessage = ex.Message; }

            return View("Result", vm);
        }
        // ── UPDATE ───────────────────────────────────────────

        [HttpPost]
        public async Task<IActionResult> RunUpdate(
            int recordCount = DefaultBatch)
        {
            var vm = new BenchmarkViewModel
            {
                PageTitle = "BulkUpdate vs Fetch + Modify + SaveChanges",
                Description =
                    $"Updating {recordCount:N0} existing products."
            };

            try
            {
                await _context.PriceHistories.ExecuteDeleteAsync();
                await _context.Products.ExecuteDeleteAsync();

                await _context.BulkInsertAsync(
                    DataSeeder.GenerateProducts(recordCount));

                var existingRaw = await _context.Products
                    .AsNoTracking().ToListAsync();
                var updatedRaw =
                    DataSeeder.GenerateUpdatedProducts(existingRaw);
                vm.RawEFResult =
                    await _rawEF.UpdateProductsAsync(updatedRaw);

                await _context.Products.ExecuteDeleteAsync();

                await _context.BulkInsertAsync(
                    DataSeeder.GenerateProducts(recordCount));

                var existingBulk = await _context.Products
                    .AsNoTracking().ToListAsync();
                var updatedBulk =
                    DataSeeder.GenerateUpdatedProducts(existingBulk);
                vm.BulkEFResult =
                    await _bulkEF.UpdateProductsAsync(updatedBulk);
            }
            catch (Exception ex)
            {
                vm.ErrorMessage = ex.Message;
            }

            return View("Result", vm);
        }


        // ── MERGE ────────────────────────────────────────────

        [HttpPost]
        public async Task<IActionResult> RunMerge(
            int recordCount = 5_000)
        {
            int newCount = recordCount / 2;
            var vm = new BenchmarkViewModel
            {
                PageTitle = "BulkMerge vs Manual Upsert",
                Description =
                    $"Merging {recordCount + newCount:N0} records " +
                    $"({recordCount:N0} updates + {newCount:N0} inserts)."
            };

            try
            {
                await _context.PriceHistories.ExecuteDeleteAsync();
                await _context.Products.ExecuteDeleteAsync();

                await _context.BulkInsertAsync(
                    DataSeeder.GenerateProducts(recordCount));

                var existingRaw = await _context.Products
                    .AsNoTracking().ToListAsync();
                var batchRaw =
                    DataSeeder.GenerateMixedBatch(existingRaw, newCount);
                vm.RawEFResult =
                    await _rawEF.MergeProductsAsync(batchRaw);

                await _context.PriceHistories.ExecuteDeleteAsync();
                await _context.Products.ExecuteDeleteAsync();

                await _context.BulkInsertAsync(
                    DataSeeder.GenerateProducts(recordCount));

                var existingBulk = await _context.Products
                    .AsNoTracking().ToListAsync();
                var batchBulk =
                    DataSeeder.GenerateMixedBatch(existingBulk, newCount);
                vm.BulkEFResult =
                    await _bulkEF.MergeProductsAsync(batchBulk);
            }
            catch (Exception ex)
            {
                vm.ErrorMessage = ex.Message;
            }

            return View("Result", vm);
        }

        // ── DELETE ───────────────────────────────────────────

        [HttpPost]
        public async Task<IActionResult> RunDelete(
            int recordCount = DefaultBatch)
        {
            var vm = new BenchmarkViewModel
            {
                PageTitle = "DeleteFromQuery vs Fetch + RemoveRange",
                Description =
                    $"Deleting inactive products from " +
                    $"{recordCount:N0} seeded records."
            };

            try
            {
                await _context.PriceHistories.ExecuteDeleteAsync();
                await _context.Products.ExecuteDeleteAsync();

                await _context.BulkInsertAsync(
                    DataSeeder.GenerateProducts(recordCount));
                vm.RawEFResult =
                    await _rawEF.DeleteInactiveProductsAsync();

                await _context.PriceHistories.ExecuteDeleteAsync();
                await _context.Products.ExecuteDeleteAsync();

                await _context.BulkInsertAsync(
                    DataSeeder.GenerateProducts(recordCount));
                vm.BulkEFResult =
                    await _bulkEF.DeleteInactiveProductsAsync();
            }
            catch (Exception ex)
            {
                vm.ErrorMessage = ex.Message;
            }

            return View("Result", vm);
        }

        // ── INCLUDE GRAPH ─────────────────────────────────────

        [HttpPost]
        public async Task<IActionResult> RunIncludeGraph(
            int recordCount = 5_000)
        {
            var vm = new BenchmarkViewModel
            {
                PageTitle = "IncludeGraph vs Standard Graph Insert",
                Description =
                    $"Inserting {recordCount:N0} products with " +
                    $"PriceHistory children (avg 2 per product)."
            };

            try
            {
                await _context.PriceHistories.ExecuteDeleteAsync();
                await _context.Products.ExecuteDeleteAsync();

                var withHistoryRaw =
                    DataSeeder.GenerateProductsWithHistory(recordCount);
                vm.RawEFResult =
                    await _rawEF.InsertProductsWithHistoryAsync(
                        withHistoryRaw);

                await _context.PriceHistories.ExecuteDeleteAsync();
                await _context.Products.ExecuteDeleteAsync();

                var withHistoryBulk =
                    DataSeeder.GenerateProductsWithHistory(recordCount);
                vm.BulkEFResult =
                    await _bulkEF.InsertProductsWithHistoryAsync(
                        withHistoryBulk);
            }
            catch (Exception ex)
            {
                vm.ErrorMessage = ex.Message;
            }

            return View("Result", vm);
        }
    }
}

 