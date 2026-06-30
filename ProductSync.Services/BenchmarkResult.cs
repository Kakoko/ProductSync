using System;
using System.Collections.Generic;
using System.Text;

namespace ProductSync.Services
{
    public class BenchmarkResult
    {
        public string Operation { get; set; } = string.Empty;
        public string Approach { get; set; } = string.Empty;
        public int RecordCount { get; set; }
        public long ElapsedMs { get; set; }
        public long MemoryUsedBytes { get; set; }

        public string ElapsedFormatted => ElapsedMs >= 1000
            ? $"{ElapsedMs / 1000.0:F2}s"
            : $"{ElapsedMs}ms";

        public string MemoryFormatted => MemoryUsedBytes >= 1024 * 1024
            ? $"{MemoryUsedBytes / (1024.0 * 1024):F1} MB"
            : $"{MemoryUsedBytes / 1024.0:F1} KB";

    }

}
