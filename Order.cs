using System;
using System.Collections.Generic;

namespace DevExpressReportSample
{
    public class Order
    {
        public string OrderNumber { get; set; }
        public List<OrderLineItem> LineItems { get; set; }
    }
}
