using Bioop.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Bioop.Data
{
    public class Order
    {
        [Key]
        [StringLength(50)]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [StringLength(20)]
        public string OrderNumber { get; set; }

        [StringLength(50)]
        public string CookieValue { get; set; }

        public byte Status { get; set; } = (byte)OrderStatus.Initial;

        public DateTime Date { get; set; } = DateTime.Now;

        public DateTime? LastUpdate { get; set; }

        public DateTime? PaymentDate { get; set; }

        [StringLength(128)]
        public string AuthCode { get; set; }

        [StringLength(128)]
        public string RefId { get; set; }

        public double? PaymentAmount { get; set; }

        public string AdminId { get; set; }

        public string AdminName { get; set; }

        public double? PostPrice { get; set; }

        public string State { get; set; }

        public string City { get; set; }

        public string Address { get; set; }

        [StringLength(10)]
        public string PostalCode { get; set; }

        [StringLength(256)]
        public string ReceiverName { get; set; }

        [StringLength(11)]
        public string PhoneNumber { get; set; }

        [StringLength(50)]
        public string TrackingCode { get; set; }

        public bool IsFinally { get; set; }

        [StringLength(450)]
        [ForeignKey("ApplicationUser")]
        public string UserId { get; set; }
        public virtual ApplicationUser ApplicationUser { get; set; }

        public int? AddressId { get; set; }
        public virtual Address AddressNavigation { get; set; }

        public int? PaymentPortalId { get; set; }
        public virtual PaymentPortal PaymentPortal { get; set; }

        public virtual ICollection<OrderDetail> OrderDetails { get; set; }
    }
}
