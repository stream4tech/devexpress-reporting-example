using System;

namespace DevExpressReportSample
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var reportGenerator = new ReportGenerator() { UseCaching = false, BatchSize = 1000 };
            reportGenerator.ProgressChanged += (s, e) =>
            {
                Console.WriteLine($"Records processed: {e.Records}");
            };
            reportGenerator.GenerateBatchedReports();
        }
    }
}
