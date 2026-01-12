using System;

namespace CrudFramework.DemoWpf.Models
{
    public class Order
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public string Number { get; set; }
        public double Total { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
