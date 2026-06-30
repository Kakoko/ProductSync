using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using Microsoft.EntityFrameworkCore;
using ProductSync.Data;
using System;
using System.Collections.Generic;
using System.Text;

namespace ProductSync.Benchmark
{
    [MemoryDiagnoser]   // shows memory allocations
    [SimpleJob]         // single run configuration
    [RankColumn]        // adds a rank column to output
    public class BulkBenchmarks
    {
        private AppDbContext _context = null!;
        private List<ProductSync.Data.Entities.Product> _products = null!;

        private const string ConnectionString =
            "Server=(localdb)\\mssqllocaldb;" +
            "Database=ProductSyncBenchDB;" +
            "Trusted_Connection=True;";

        [Params(1_000, 5_000, 10_000)]
        public int RecordCount { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer(ConnectionString).Options;
            _context = new AppDbContext(options);
            _context.Database.EnsureCreated();
        }

        [IterationSetup]
        public void IterationSetup()
        {
            _context.PriceHistories.ExecuteDelete();
            _context.Products.ExecuteDelete();
            _products = DataSeeder.GenerateProducts(RecordCount);
        }

        [Benchmark(Baseline = true,
            Description = "Raw EF — AddRange + SaveChanges")]
        public async Task Insert_RawEF()
        {
            await _context.Products.AddRangeAsync(_products);
            await _context.SaveChangesAsync();
        }

        [Benchmark(Description = "EF Extensions — BulkInsert")]
        public async Task Insert_BulkInsert()
            => await _context.BulkInsertAsync(_products);


        [GlobalCleanup]
        public void Cleanup()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
        }
    }

    public class Program
    {
        public static void Main(string[] args)
            => BenchmarkRunner.Run<BulkBenchmarks>();
    }


}
