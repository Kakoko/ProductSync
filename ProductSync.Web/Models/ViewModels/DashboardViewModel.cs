namespace ProductSync.Web.Models.ViewModels
{
    public class DashboardViewModel
    {
        public int TotalProducts { get; set; }
        public int ActiveProducts { get; set; }
        public int InactiveProducts { get; set; }
        public decimal AveragePrice { get; set; }
        public int TotalPriceHistoryRecords { get; set; }

    }
}
