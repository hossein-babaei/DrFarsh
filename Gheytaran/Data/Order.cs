using Gheytaran.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gheytaran.Data
{
    public class Order
    {
        [Key]
        [StringLength(50)]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        public string Number { get; set; }

        public DateTime CreateDate { get; set; } = DateTime.Now;

        public DateTime LastUpdate { get; set; } = DateTime.Now;

        public DateTime? PaymentDate { get; set; }

        [StringLength(128)]
        public string AuthCode { get; set; }

        [StringLength(128)]
        public string RefId { get; set; }

        public double? PaymentAmount { get; set; }

        public string AdminId { get; set; }

        public string AdminName { get; set; }

        public double? PostPrice { get; set; }

        public int? AddressId { get; set; }

        public string AdditionalInfo { get; set; } //OrderAdditionalInfoVM

        [StringLength(50)]
        public string TrackingCode { get; set; }

        public byte Status { get; set; } = (byte)OrderStatus.Initial;

        [StringLength(50)]
        public string CookieValue { get; set; }

        [StringLength(450)]
        [ForeignKey("ApplicationUser")]
        public string UserId { get; set; }
        public virtual ApplicationUser ApplicationUser { get; set; }

        public int? PaymentPortalId { get; set; }
        public virtual PaymentPortal PaymentPortal { get; set; }

        public int? PromotionCodeId { get; set; }
        public virtual PromotionCode PromotionCode { get; set; }

        public virtual ICollection<OrderDetail> OrderDetails { get; set; }
    }
}
