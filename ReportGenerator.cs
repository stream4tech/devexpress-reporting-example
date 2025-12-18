using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Drawing;
using DevExpress.XtraReports.UI;
using DevExpress.XtraPrinting;
using System.Data.SqlClient;
using DevExpress.XtraPrinting.Caching;
using System.IO;

namespace DevExpressReportSample
{

    public class ReportGenerator
    {
        public bool UseCaching { get; set; }
        public int BatchSize { get; set; } = 5000;

        public event EventHandler<ProgressChangedEventArgs> ProgressChanged;

        public class ProgressChangedEventArgs : EventArgs
        {
            public int Records { get; private set; }
            public ProgressChangedEventArgs(int records)
            {
                Records = records;
            }
        }
        public void GenerateBatchedReports()
        {
            var lastOrderNumber = "";
            int batchSize = BatchSize;
            bool hasMoreData = true;
            var fileSequence = 0;
            var basePath = Path.Combine(Environment.CurrentDirectory, "output");
            if(!Directory.Exists(basePath))
            {
                Directory.CreateDirectory(basePath);
            }
            var recordsDone = 0;
            var useCaching = UseCaching;
            DocumentStorage storage = null;
            if(useCaching)
            {
                storage = new FileDocumentStorage(Path.Combine(basePath, "temp"));
            }

            while (hasMoreData)
            {
                var orders = GetBatch(lastOrderNumber, batchSize);
                if (orders.Count == 0) break;
                hasMoreData = orders.Count == batchSize;

                var fileName = @"output_" + fileSequence++.ToString("D4") + ".pdf";

                using (XtraReport report = CreateReportStructure())
                {
                    report.DataSource = orders;
                    if (UseCaching)
                    {
                        var cachedReportSource = new CachedReportSource(report, storage);
                        cachedReportSource.CreateDocument();
                    }
                    new PdfStreamingExporter(report, true).Export(Path.Combine(basePath, fileName));
                }
                lastOrderNumber = orders.Last().OrderNumber;
                recordsDone += orders.Count;
                ProgressChanged?.Invoke(this, new ProgressChangedEventArgs(recordsDone));
            }
        }

        private XtraReport CreateReportStructure()
        {
            XtraReport report = new XtraReport();

            // 1. Master Band (Orders)
            DetailBand masterDetail = new DetailBand { HeightF = 30 };
            report.Bands.Add(masterDetail);

            XRLabel orderLabel = new XRLabel { BoundsF = new RectangleF(0, 0, 200, 25) };
            // Bind to property of the 'Order' class
            orderLabel.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", "[OrderNumber]"));
            masterDetail.Controls.Add(orderLabel);

            // 2. Detail Band (Order Line Items)
            // Creating a DetailReportBand is the key for hierarchical data
            DetailReportBand detailReportBand = new DetailReportBand();
            // Set DataMember to the property name of the collection inside 'Order' class
            detailReportBand.DataMember = "LineItems";
            report.Bands.Add(detailReportBand);

            DetailBand lineItemDetail = new DetailBand { HeightF = 25 };
            detailReportBand.Bands.Add(lineItemDetail);

            XRLabel itemLabel = new XRLabel { BoundsF = new RectangleF(20, 0, 300, 20) };
            // Bind to property of the 'LineItem' class
            itemLabel.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", "[ProductName]"));
            lineItemDetail.Controls.Add(itemLabel);

            return report;
        }

        private const int demoSize = 65000;
        private int ordersGenerated = 0;

        public List<Order> GetBatch(string lastOrderNo, int batchSize)
        {
            /*
            using (var connection = new SqlConnection(YourConnString))
            {
                string sql = @"
            DECLARE @OrderIds TABLE (OrderId INT PRIMARY KEY);
            INSERT INTO @OrderIds (OrderId)
                SELECT TOP (@batchSize) OrderId FROM vwOrderList 
                WHERE OrderNumber > @lastOrderNo ORDER BY OrderNumber;

            -- Result Set 1: Orders
            SELECT * FROM vwOrderList WHERE OrderId IN (SELECT OrderId FROM @OrderIds);

            -- Result Set 2: Line Items
            SELECT * FROM vwOrderDetailList WHERE OrderId IN (SELECT OrderId FROM @OrderIds);";

                using (var multi = connection.QueryMultiple(sql, new { lastOrderNo, batchSize }))
                {
                    // Read all orders into a dictionary for O(1) lookup
                    var orders = multi.Read<Order>().ToDictionary(o => o.OrderId);

                    // Read all line items and attach to their parent order
                    var lineItems = multi.Read<LineItem>();
                    foreach (var item in lineItems)
                    {
                        if (orders.TryGetValue(item.OrderId, out var parentOrder))
                        {
                            parentOrder.LineItems.Add(item);
                        }
                    }
                    return orders.Values.ToList();
                }
            }
            */
            List<Order> orders = new List<Order>();
            var size = ordersGenerated + batchSize > demoSize ? demoSize - ordersGenerated : batchSize;
            for(int i = 0; i < size; i++)
            {
                var order = new Order
                {
                    OrderNumber = (ordersGenerated + 1).ToString("D8"),
                    LineItems = new List<OrderLineItem>()
                };
                orders.Add(order);
                var lineItems = order.LineItems;
                var lineItemCount = new Random().Next(10, 20);
                for(int j = 0; j < lineItemCount; j++)
                {
                    lineItems.Add(new OrderLineItem
                    {
                        ProductName = "Product " + new Random().Next(1, 100).ToString("D3")
                    });
                }
                ordersGenerated++;
            }
            return orders;
        }
    }
}
