using System.Collections.Concurrent;
using System.Data;
using LojaVirtual.Data;
using LojaVirtual.Models;
using LojaVirtual.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace LojaVirtual.Services;

public sealed class OrderPaymentService
{
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> PreferenceLocks = new();
    private readonly AppDbContext _context;
    private readonly IMercadoPagoService _mercadoPago;
    private readonly IConfiguration _configuration;
    private readonly IOrderNotificationOutbox _notifications;

    public OrderPaymentService(
        AppDbContext context,
        IMercadoPagoService mercadoPago,
        IConfiguration configuration,
        IOrderNotificationOutbox? notifications = null)
    {
        _context = context;
        _mercadoPago = mercadoPago;
        _configuration = configuration;
        _notifications = notifications ?? new NoopOrderNotificationOutbox();
    }

    public async Task<OrderPaymentAttempt> EnsurePreferenceAsync(Order order, CancellationToken cancellationToken = default)
    {
        var gate = PreferenceLocks.GetOrAdd(order.Id, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            return await EnsurePreferenceCoreAsync(order, cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<OrderPaymentAttempt> EnsurePreferenceCoreAsync(
        Order order,
        CancellationToken cancellationToken)
    {
        var expirationMinutes = _configuration.GetValue("MercadoPago:PreferenceExpirationMinutes", 30);
        OrderPaymentAttempt attempt;

        await using (var transaction = await _context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken))
        {
            var current = await _context.Orders
                .Include(item => item.Items)
                .ThenInclude(item => item.Product)
                .Include(item => item.PaymentAttempts)
                .SingleOrDefaultAsync(item => item.Id == order.Id, cancellationToken)
                ?? throw new PaymentEligibilityException("order_not_found", "O pedido não foi encontrado.");

            var latestPaymentStatus = current.PaymentAttempts
                .OrderByDescending(item => item.AttemptNumber)
                .Select(item => item.Status)
                .FirstOrDefault();
            if (latestPaymentStatus is PaymentStatusWorkflow.Approved
                or PaymentStatusWorkflow.StockReview
                or PaymentStatusWorkflow.Processing
                or PaymentStatusWorkflow.Rejected
                or PaymentStatusWorkflow.Cancelled
                or PaymentStatusWorkflow.Expired
                or PaymentStatusWorkflow.Refunded)
            {
                throw new PaymentEligibilityException(
                    "payment_not_eligible",
                    "O estado financeiro atual não permite iniciar ou retomar este pagamento.");
            }

            await EnsureOrderIsEligibleAsync(current, cancellationToken);

            attempt = current.PaymentAttempts
                .OrderByDescending(item => item.AttemptNumber)
                .FirstOrDefault(item => item.Status is not PaymentStatusWorkflow.Rejected and
                                        not PaymentStatusWorkflow.Cancelled and
                                        not PaymentStatusWorkflow.Expired &&
                                        !string.IsNullOrWhiteSpace(item.CheckoutUrl))
                ?? current.PaymentAttempts.FirstOrDefault(item =>
                    item.Status == PaymentStatusWorkflow.CreatingPreference &&
                    string.IsNullOrWhiteSpace(item.CheckoutUrl))
                ?? CreatePreferenceAttempt(current, expirationMinutes);

            if (string.IsNullOrWhiteSpace(attempt.CheckoutUrl))
            {
                attempt.ExpiresAtUtc ??= DateTime.UtcNow.AddMinutes(expirationMinutes);
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            order = current;
        }

        if (!string.IsNullOrWhiteSpace(attempt.CheckoutUrl)) return attempt;

        // The intent and its stable Mercado Pago idempotency key are persisted
        // before the external call. A retry after a crash therefore reuses the
        // same key and lets Mercado Pago deduplicate the preference creation.
        var preference = await _mercadoPago.CreatePreferenceAsync(
            order,
            attempt.IdempotencyKey,
            cancellationToken);

        attempt.PreferenceId = preference.PreferenceId;
        attempt.CheckoutUrl = preference.InitPoint;
        attempt.Status = PaymentStatusWorkflow.AwaitingPayment;
        attempt.UpdatedAtUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
        return attempt;
    }

    private async Task EnsureOrderIsEligibleAsync(Order order, CancellationToken cancellationToken)
    {
        var quantities = order.Items
            .GroupBy(item => item.ProductId)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Quantity));
        var productIds = quantities.Keys.ToArray();
        var products = await _context.Products
            .Where(product => productIds.Contains(product.Id))
            .ToDictionaryAsync(product => product.Id, cancellationToken);

        foreach (var (productId, quantity) in quantities)
        {
            if (!products.TryGetValue(productId, out var product) || !product.IsActive || !product.IsAvailable)
                throw new PaymentEligibilityException("product_not_available", "Um produto do pedido nÃ£o estÃ¡ mais disponÃ­vel.");
            if (quantity < 1 || quantity > 1000)
                throw new PaymentEligibilityException("invalid_quantity", "A quantidade deve ser um nÃºmero inteiro entre 1 e 1000.");
        }
    }

    private async Task EnsureActiveReservationAsync(Order order, CancellationToken cancellationToken)
    {
        if (!string.Equals(order.Status, OrderStatusWorkflow.Pending, StringComparison.Ordinal))
        {
            throw new PaymentEligibilityException(
                "order_not_pending",
                "O pedido não está pendente e não pode iniciar um pagamento.");
        }

        var quantities = order.Items
            .GroupBy(item => item.ProductId)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Quantity));
        var productIds = quantities.Keys.ToArray();
        var products = await _context.Products
            .Where(product => productIds.Contains(product.Id))
            .ToDictionaryAsync(product => product.Id, cancellationToken);
        foreach (var (productId, quantity) in quantities)
        {
            if (!products.TryGetValue(productId, out var product) || !product.IsActive || !product.IsAvailable)
            {
                throw new PaymentEligibilityException(
                    "product_not_available",
                    "Um produto do pedido não está mais disponível.");
            }

            var available = 1000;
            if (quantity < 1 || quantity > available)
            {
                throw new PaymentEligibilityException(
                    "invalid_quantity",
                    "O estoque disponível não é suficiente para retomar o pagamento.");
            }
        }

    }

    private static OrderPaymentAttempt CreatePreferenceAttempt(Order order, int expirationMinutes)
    {
        var attemptNumber = order.PaymentAttempts
            .Select(item => item.AttemptNumber)
            .DefaultIfEmpty(0)
            .Max() + 1;
        var attempt = new OrderPaymentAttempt
        {
            OrderId = order.Id,
            AttemptNumber = attemptNumber,
            Status = PaymentStatusWorkflow.CreatingPreference,
            Amount = order.Total,
            Currency = "BRL",
            IdempotencyKey = $"angel-order-{order.Id}-attempt-{attemptNumber}",
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(expirationMinutes)
        };
        order.PaymentAttempts.Add(attempt);
        return attempt;
    }

    public async Task<bool> ProcessPaymentAsync(MercadoPagoPaymentResult payment, CancellationToken cancellationToken = default)
    {
        var result = await ProcessPaymentResultAsync(payment, cancellationToken);
        return result is PaymentProcessingResult.Processed or PaymentProcessingResult.Duplicate;
    }

    public async Task<PaymentProcessingResult> ProcessPaymentResultAsync(
        MercadoPagoPaymentResult payment,
        CancellationToken cancellationToken = default)
    {
        if (!int.TryParse(payment.ExternalReference, out var orderId)) return PaymentProcessingResult.Invalid;

        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var order = await _context.Orders
            .Include(item => item.Items).ThenInclude(item => item.Product)
            .Include(item => item.PaymentAttempts)
            .SingleOrDefaultAsync(item => item.Id == orderId, cancellationToken);
        if (order is null) return PaymentProcessingResult.Invalid;

        var attempt = order.PaymentAttempts.FirstOrDefault(item => item.PreferenceId == payment.PreferenceId)
            ?? order.PaymentAttempts.OrderByDescending(item => item.AttemptNumber).FirstOrDefault();
        if (attempt is null || (attempt.PreferenceId is not null && payment.PreferenceId is not null && attempt.PreferenceId != payment.PreferenceId)) return PaymentProcessingResult.Invalid;
        if (payment.Amount != order.Total || !string.Equals(payment.Currency, "BRL", StringComparison.OrdinalIgnoreCase)) return PaymentProcessingResult.Invalid;
        var incomingStatus = PaymentStatusWorkflow.FromMercadoPago(payment.Status);

        // A cancellation may commit just before a delayed webhook arrives. Preserve
        // that payment history, but never revive the order or consume stock again.
        if (order.Status == OrderStatusWorkflow.Cancelled)
        {
            if (attempt.PaymentId is not null && attempt.PaymentId != payment.PaymentId) return PaymentProcessingResult.Invalid;

            if (attempt.PaymentId == payment.PaymentId && attempt.Status == incomingStatus)
            {
                return PaymentProcessingResult.Duplicate;
            }

            attempt.PaymentId = payment.PaymentId;
            attempt.Status = incomingStatus;
            attempt.UpdatedAtUtc = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return PaymentProcessingResult.Processed;
        }

        if (attempt.PaymentId == payment.PaymentId)
        {
            if (attempt.Status == PaymentStatusWorkflow.Approved && incomingStatus != PaymentStatusWorkflow.Refunded)
                return PaymentProcessingResult.Duplicate;
            if (attempt.Status == PaymentStatusWorkflow.StockReview && incomingStatus is not PaymentStatusWorkflow.Approved and not PaymentStatusWorkflow.Refunded)
                return PaymentProcessingResult.Duplicate;
            if (PaymentStatusWorkflow.IsTerminal(attempt.Status) && incomingStatus != PaymentStatusWorkflow.Refunded)
                return PaymentProcessingResult.Duplicate;
            if (attempt.Status == PaymentStatusWorkflow.Refunded)
                return PaymentProcessingResult.Duplicate;
        }
        if (attempt.PaymentId is not null && attempt.PaymentId != payment.PaymentId) return PaymentProcessingResult.Invalid;

        attempt.PaymentId = payment.PaymentId;
        attempt.Status = incomingStatus;
        attempt.UpdatedAtUtc = DateTime.UtcNow;

        if (attempt.Status == PaymentStatusWorkflow.Approved)
        {
            order.Status = OrderStatusWorkflow.Preparing;
        }
        else if (attempt.Status is PaymentStatusWorkflow.Rejected or PaymentStatusWorkflow.Cancelled or PaymentStatusWorkflow.Expired)
        {
            order.Status = OrderStatusWorkflow.Cancelled;
        }
        else if (attempt.Status == PaymentStatusWorkflow.Refunded)
        {
            if (order.Status == OrderStatusWorkflow.Preparing)
            {
                order.Status = OrderStatusWorkflow.Cancelled;
            }
        }

        if (attempt.Status == PaymentStatusWorkflow.Approved
            && order.Status == OrderStatusWorkflow.Preparing)
        {
            await _notifications.EnqueueAsync(
                order,
                OrderNotificationEventTypes.PaymentApprovedPreparing,
                cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return PaymentProcessingResult.Processed;
    }

}

public sealed class PaymentEligibilityException : Exception
{
    public PaymentEligibilityException(string code, string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}
