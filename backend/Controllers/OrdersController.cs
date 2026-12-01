using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using LojaVirtual.Data;
using LojaVirtual.Models;
using LojaVirtual.Services;

namespace LojaVirtual.Controllers
{
    [Authorize(Policy = "AdminOnly")]
    public class OrdersController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IOrderNotificationOutbox _notifications;
        private readonly IMelhorEnvioShipmentService? _shipments;

        public OrdersController(AppDbContext context, IOrderNotificationOutbox? notifications = null, IMelhorEnvioShipmentService? shipments = null)
        {
            _context = context;
            _notifications = notifications ?? new NoopOrderNotificationOutbox();
            _shipments = shipments;
        }

        // GET: Orders
        public async Task<IActionResult> Index()
        {
            var orders = await _context.Orders
                .Include(order => order.PaymentAttempts)
                .AsNoTracking()
                .OrderByDescending(order => order.CreatedAt)
                .ToListAsync();
            foreach (var order in orders)
            {
                order.CreatedAt = AdminDisplayTimeZone.ToBrasilia(order.CreatedAt);
            }
            return View(orders);
        }

        // GET: Orders/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var order = await _context.Orders
                .Include(order => order.Items)
                .ThenInclude(item => item.Product)
                .Include(order => order.PaymentAttempts)
                .Include(order => order.Shipment)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (order == null)
            {
                return NotFound();
            }

            order.CreatedAt = AdminDisplayTimeZone.ToBrasilia(order.CreatedAt);
            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> PrepareShipment(int id, CancellationToken cancellationToken) => RunShipmentActionAsync(id, "prepare", cancellationToken);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> PurchaseShipment(int id, CancellationToken cancellationToken) => RunShipmentActionAsync(id, "purchase", cancellationToken);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> GenerateShipmentLabel(int id, CancellationToken cancellationToken) => RunShipmentActionAsync(id, "generate", cancellationToken);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> PrintShipmentLabel(int id, CancellationToken cancellationToken) => RunShipmentActionAsync(id, "print", cancellationToken);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> TrackShipment(int id, CancellationToken cancellationToken) => RunShipmentActionAsync(id, "track", cancellationToken);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateManualShipment(int id, string? shippingProvider, string? trackingCode)
        {
            var order = await _context.Orders.Include(item => item.Shipment).Include(item => item.PaymentAttempts).FirstOrDefaultAsync(item => item.Id == id);
            if (order == null) return NotFound();
            if (order.PaymentAttempts.OrderByDescending(item => item.AttemptNumber).FirstOrDefault()?.Status != PaymentStatusWorkflow.Approved)
            {
                TempData["ShippingError"] = "O despacho manual exige pagamento aprovado.";
                return RedirectToAction(nameof(Details), new { id });
            }

            shippingProvider = string.IsNullOrWhiteSpace(shippingProvider) ? null : shippingProvider.Trim();
            trackingCode = string.IsNullOrWhiteSpace(trackingCode) ? null : trackingCode.Trim();
            if (shippingProvider?.Length > 120 || trackingCode?.Length > 80)
            {
                TempData["ShippingError"] = "Transportadora ou código de rastreio excede o tamanho permitido.";
                return RedirectToAction(nameof(Details), new { id });
            }

            order.ShippingProvider = shippingProvider;
            if (order.Shipment is null && (shippingProvider is not null || trackingCode is not null))
            {
                order.Shipment = new OrderShipment { OrderId = order.Id, Order = order, IdempotencyKey = $"angel-shipment-{order.Id}" };
                _context.OrderShipments.Add(order.Shipment);
            }
            if (order.Shipment is not null)
            {
                order.Shipment.Provider = shippingProvider ?? order.Shipment.Provider;
                order.Shipment.TrackingCode = trackingCode;
                order.Shipment.TrackingStatus = trackingCode is null ? null : "Manual";
                order.Shipment.UpdatedAtUtc = DateTime.UtcNow;
            }
            await _context.SaveChangesAsync();
            TempData["ShippingSuccess"] = "Transportadora e rastreio atualizados manualmente.";
            return RedirectToAction(nameof(Details), new { id });
        }

        private async Task<IActionResult> RunShipmentActionAsync(int id, string operation, CancellationToken cancellationToken)
        {
            if (_shipments is null)
            {
                TempData["ShippingError"] = "A integração de remessas não está disponível.";
                return RedirectToAction(nameof(Details), new { id });
            }

            try
            {
                var shipment = operation switch
                {
                    "prepare" => await _shipments.PrepareAsync(id, cancellationToken),
                    "purchase" => await _shipments.PurchaseAsync(id, cancellationToken),
                    "generate" => await _shipments.GenerateAsync(id, cancellationToken),
                    "print" => await _shipments.PrintAsync(id, cancellationToken),
                    "track" => await _shipments.TrackAsync(id, cancellationToken),
                    _ => throw new InvalidOperationException("Operação de remessa inválida.")
                };
                TempData["ShippingSuccess"] = $"Remessa atualizada: {shipment.Status}.";
            }
            catch (ShippingOperationException exception)
            {
                TempData["ShippingError"] = exception.Message;
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: Orders/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Orders/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,CustomerName,Email,Phone,Address,Total,CreatedAt")] Order order)
        {
            if (ModelState.IsValid)
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();
                order.Status = OrderStatusWorkflow.Pending;
                _context.Add(order);
                await _context.SaveChangesAsync();
                await _notifications.EnqueueAsync(order, OrderNotificationEventTypes.OrderCreated);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string nextStatus)
        {
            var order = await _context.Orders
                .Include(item => item.PaymentAttempts)
                .FirstOrDefaultAsync(item => item.Id == id);
            if (order == null)
            {
                return NotFound();
            }

            if (!OrderStatusWorkflow.IsAllowedTransition(order.Status, nextStatus))
            {
                TempData["StatusError"] = "A transição de status solicitada não é permitida.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var paymentStatus = order.PaymentAttempts
                .OrderByDescending(item => item.AttemptNumber)
                .Select(item => item.Status)
                .FirstOrDefault();
            if (order.PaymentAttempts.Count > 0 && paymentStatus != PaymentStatusWorkflow.Approved)
            {
                TempData["StatusError"] = "O pedido só pode avançar após pagamento aprovado e estoque confirmado.";
                return RedirectToAction(nameof(Details), new { id });
            }

            order.Status = nextStatus;
            if (nextStatus == OrderStatusWorkflow.Preparing
                && paymentStatus == PaymentStatusWorkflow.Approved)
            {
                await _notifications.EnqueueAsync(
                    order,
                    OrderNotificationEventTypes.PaymentApprovedPreparing);
            }
            else if (nextStatus == OrderStatusWorkflow.Shipped)
            {
                await _notifications.EnqueueAsync(order, OrderNotificationEventTypes.OrderShipped);
            }
            else if (nextStatus == OrderStatusWorkflow.Delivered)
            {
                await _notifications.EnqueueAsync(order, OrderNotificationEventTypes.OrderDelivered);
            }
            await _context.SaveChangesAsync();

            TempData["StatusSuccess"] = $"Status atualizado para {nextStatus}.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: Orders/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var order = await _context.Orders.FindAsync(id);
            if (order == null)
            {
                return NotFound();
            }
            return View(order);
        }

        // POST: Orders/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,CustomerName,Email,Phone,Address")] Order order)
        {
            if (id != order.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var existingOrder = await _context.Orders.FirstOrDefaultAsync(item => item.Id == id);
                    if (existingOrder == null)
                    {
                        return NotFound();
                    }

                    existingOrder.CustomerName = order.CustomerName;
                    existingOrder.Email = order.Email;
                    existingOrder.Phone = order.Phone;
                    existingOrder.Address = order.Address;
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!OrderExists(order.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(order);
        }

        // GET: Orders/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var order = await _context.Orders
                .FirstOrDefaultAsync(m => m.Id == id);
            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        // POST: Orders/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order != null)
            {
                _context.Orders.Remove(order);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool OrderExists(int id)
        {
            return _context.Orders.Any(e => e.Id == id);
        }
    }
}
