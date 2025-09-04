using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SmartInventorySystem.Models
{
    public enum OrderStatus
    {
        Pending = 0,
        Processing = 1,
        Shipped = 2,
        Delivered = 3,
        Cancelled = 4
    }

    public class Order
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string OrderNumber { get; set; } = Guid.NewGuid().ToString().Substring(0, 8); 

        [Required]
        public string CustomerName { get; set; }

        [Required]
        [EmailAddress]
        public string CustomerEmail { get; set; }
        
        private DateTime _orderDate = DateTime.UtcNow;
        public DateTime OrderDate
        {
            get => _orderDate;
            set => _orderDate = DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }
       
        [Required]
        public OrderStatus Status { get; set; } = OrderStatus.Pending;
        
        public string History { get; set; } = "Order Created"; 

   
        public ICollection<OrderItem> OrderItems { get; set; }
        
        public void AddHistoryEntry(string action)
        {
            History += $"\n[{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}] {action}";
        }
    }
}