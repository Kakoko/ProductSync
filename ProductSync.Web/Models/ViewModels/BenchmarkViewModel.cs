using ProductSync.Services;

namespace ProductSync.Web.Models.ViewModels
{
    public class BenchmarkViewModel
    {
        public string PageTitle { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public BenchmarkResult? RawEFResult { get; set; }
        public BenchmarkResult? BulkEFResult { get; set; }
        public string? ErrorMessage { get; set; }

        public bool HasResults =>
            RawEFResult != null && BulkEFResult != null;

        public double SpeedupFactor =>
            HasResults && BulkEFResult!.ElapsedMs > 0
                ? Math.Round((double)RawEFResult!.ElapsedMs
                    / BulkEFResult!.ElapsedMs, 1)
                : 0;

    }
}
