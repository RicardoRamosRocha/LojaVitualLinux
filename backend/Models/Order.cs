namespace LojaVirtual.Models
{
    public class Order
    {
        public int Id { get; set; }

        public string CustomerName { get; set; } = "";

        public string Email { get; set; } = "";

        public string Phone { get; set; } = "";

        // Stored as digits only so leading zeroes are preserved.
        public string? RecipientDocument { get; set; }

        public string Address { get; set; } = "";

        public decimal Total { get; set; }

        public string Status { get; set; } = "Pendente";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<OrderItem> Items { get; set; }
            = new List<OrderItem>();

        public string ZipCode { get; set; } = "";    

        // Structured delivery fields are nullable for compatibility with legacy orders.
        public string? AddressNumber { get; set; }
        public string? AddressComplement { get; set; }
        public string? Neighborhood { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }

        public string ShippingMethod { get; set; } = "";

        public decimal? ShippingCost { get; set; }

        public string? ShippingProvider { get; set; }

        public string? ShippingServiceId { get; set; }

        public string? ShippingServiceName { get; set; }

        public int? ShippingDeliveryTime { get; set; }

        public DateTimeOffset? ShippingQuotedAtUtc { get; set; }

        public string? ShippingQuoteId { get; set; }

        public string? IdempotencyKey { get; set; }

        public string? IdempotencyFingerprint { get; set; }

        public ICollection<OrderStockReservation> StockReservations { get; set; }
            = new List<OrderStockReservation>();

        public ICollection<OrderAccessCredential> AccessCredentials { get; set; }
            = new List<OrderAccessCredential>();

        public ICollection<OrderAccessRecoveryToken> AccessRecoveryTokens { get; set; }
            = new List<OrderAccessRecoveryToken>();

        public ICollection<OrderPaymentAttempt> PaymentAttempts { get; set; }
            = new List<OrderPaymentAttempt>();

        public OrderShipment? Shipment { get; set; }
        
    }
}
