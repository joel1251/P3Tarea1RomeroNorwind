using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using nortwind.Data;
using nortwind.Models;
using System.Security.Claims;

namespace nortwind.Controllers
{
    [Authorize(Roles = "Customer")]
    public class StoreController : Controller
    {
        private readonly NortWindContext _context;
        private const string CartSessionKey = "CartSessionKey";

        public StoreController(NortWindContext context)
        {
            _context = context;
        }

        // GET: Store (Products Catalog)
        public async Task<IActionResult> Index(string searchString, string sortOrder)
        {
            ViewData["CurrentFilter"] = searchString;
            ViewData["CurrentSort"] = sortOrder;

            // LINQ: Productos disponibles (stock mayor que cero y no descontinuados)
            var productsQuery = _context.Products
                .Include(p => p.Category)
                .Include(p => p.Supplier)
                .Where(p => p.UnitsInStock > 0 && p.Discontinued == 0);

            // LINQ: Búsqueda por nombre
            if (!string.IsNullOrEmpty(searchString))
            {
                productsQuery = productsQuery.Where(p => p.ProductName.Contains(searchString));
            }

            // LINQ: Ordenamiento
            productsQuery = sortOrder switch
            {
                "name_desc" => productsQuery.OrderByDescending(p => p.ProductName),
                "price" => productsQuery.OrderBy(p => p.UnitPrice),
                "price_desc" => productsQuery.OrderByDescending(p => p.UnitPrice),
                _ => productsQuery.OrderBy(p => p.ProductName),
            };

            return View(await productsQuery.ToListAsync());
        }

        // POST: Store/AddToCart
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(short productId, int quantity)
        {
            if (quantity <= 0)
            {
                TempData["ErrorMessage"] = "La cantidad debe ser mayor a cero.";
                return RedirectToAction(nameof(Index));
            }

            var product = await _context.Products.FindAsync(productId);
            
            if (product == null || product.Discontinued != 0 || product.UnitsInStock <= 0)
            {
                TempData["ErrorMessage"] = "El producto no existe o ya no está disponible.";
                return RedirectToAction(nameof(Index));
            }

            if (quantity > product.UnitsInStock)
            {
                TempData["ErrorMessage"] = $"Stock insuficiente. Solo hay {product.UnitsInStock} unidades disponibles.";
                return RedirectToAction(nameof(Index));
            }

            var cart = HttpContext.Session.Get<CartViewModel>(CartSessionKey) ?? new CartViewModel();

            var existingItem = cart.Items.FirstOrDefault(i => i.ProductId == productId);
            if (existingItem != null)
            {
                if (existingItem.Quantity + quantity > product.UnitsInStock)
                {
                    TempData["ErrorMessage"] = "No puedes agregar más unidades que las disponibles en stock.";
                    return RedirectToAction(nameof(Index));
                }
                existingItem.Quantity += quantity;
            }
            else
            {
                cart.Items.Add(new CartItemViewModel
                {
                    ProductId = product.ProductId,
                    ProductName = product.ProductName,
                    UnitPrice = (decimal)(product.UnitPrice ?? 0),
                    Quantity = quantity
                });
            }

            HttpContext.Session.Set(CartSessionKey, cart);
            TempData["SuccessMessage"] = "Producto agregado al carrito.";
            
            return RedirectToAction(nameof(Index));
        }

        // GET: Store/Cart
        public IActionResult Cart()
        {
            var cart = HttpContext.Session.Get<CartViewModel>(CartSessionKey) ?? new CartViewModel();
            return View(cart);
        }

        // POST: Store/UpdateCart
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCart(short productId, int quantity)
        {
            if (quantity <= 0)
            {
                return RedirectToAction(nameof(RemoveFromCart), new { productId });
            }

            var product = await _context.Products.FindAsync(productId);
            if (product == null)
            {
                TempData["ErrorMessage"] = "Producto no encontrado.";
                return RedirectToAction(nameof(Cart));
            }

            if (quantity > product.UnitsInStock)
            {
                TempData["ErrorMessage"] = $"Stock insuficiente. Solo hay {product.UnitsInStock} unidades disponibles.";
                return RedirectToAction(nameof(Cart));
            }

            var cart = HttpContext.Session.Get<CartViewModel>(CartSessionKey) ?? new CartViewModel();
            var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
            
            if (item != null)
            {
                item.Quantity = quantity;
                HttpContext.Session.Set(CartSessionKey, cart);
            }

            return RedirectToAction(nameof(Cart));
        }

        // POST: Store/RemoveFromCart
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RemoveFromCart(short productId)
        {
            var cart = HttpContext.Session.Get<CartViewModel>(CartSessionKey) ?? new CartViewModel();
            var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
            
            if (item != null)
            {
                cart.Items.Remove(item);
                HttpContext.Session.Set(CartSessionKey, cart);
            }

            return RedirectToAction(nameof(Cart));
        }

        // POST: Store/ClearCart
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ClearCart()
        {
            HttpContext.Session.Remove(CartSessionKey);
            return RedirectToAction(nameof(Cart));
        }

        // GET: Store/Checkout
        public IActionResult Checkout()
        {
            var cart = HttpContext.Session.Get<CartViewModel>(CartSessionKey) ?? new CartViewModel();
            
            if (!cart.Items.Any())
            {
                TempData["ErrorMessage"] = "Tu carrito está vacío.";
                return RedirectToAction(nameof(Index));
            }

            return View(cart);
        }

        // POST: Store/CheckoutConfirm
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckoutConfirm()
        {
            var cart = HttpContext.Session.Get<CartViewModel>(CartSessionKey) ?? new CartViewModel();
            
            if (!cart.Items.Any())
            {
                TempData["ErrorMessage"] = "Tu carrito está vacío.";
                return RedirectToAction(nameof(Index));
            }

            // Fixed customer ID for the test user to maintain referential integrity in Northwind
            string testCustomerId = "ALFKI"; 

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // Crear orden
                var order = new Order
                {
                    CustomerId = testCustomerId,
                    OrderDate = DateOnly.FromDateTime(DateTime.Now),
                    RequiredDate = DateOnly.FromDateTime(DateTime.Now.AddDays(7)),
                    ShipName = "Compra Web",
                    ShipAddress = "Dirección Registrada",
                    ShipCity = "Ciudad",
                    ShipCountry = "País"
                };

                _context.Orders.Add(order);
                await _context.SaveChangesAsync(); // Para obtener el OrderId

                // Procesar detalles y actualizar inventario
                foreach (var item in cart.Items)
                {
                    var product = await _context.Products.FindAsync(item.ProductId);

                    if (product == null)
                    {
                        throw new Exception($"El producto '{item.ProductName}' no existe.");
                    }

                    if (product.Discontinued != 0)
                    {
                        throw new Exception($"El producto '{item.ProductName}' está descontinuado.");
                    }

                    if (item.Quantity > product.UnitsInStock)
                    {
                        throw new Exception($"Stock insuficiente para '{item.ProductName}'. Disponible: {product.UnitsInStock}");
                    }

                    // Crear detalle
                    var orderDetail = new OrderDetail
                    {
                        OrderId = order.OrderId,
                        ProductId = product.ProductId,
                        UnitPrice = (float)product.UnitPrice, // Obtener precio de BD por seguridad
                        Quantity = (short)item.Quantity,
                        Discount = 0
                    };

                    _context.OrderDetails.Add(orderDetail);

                    // Actualizar inventario
                    product.UnitsInStock = (short)(product.UnitsInStock - item.Quantity);
                    _context.Products.Update(product);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                // Vaciar carrito
                HttpContext.Session.Remove(CartSessionKey);

                TempData["SuccessMessage"] = $"Compra realizada con éxito. Tu número de orden es: {order.OrderId}";
                return RedirectToAction(nameof(MyOrders));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = $"Error al procesar la compra: {ex.Message}";
                return RedirectToAction(nameof(Cart));
            }
        }

        // GET: Store/MyOrders
        public async Task<IActionResult> MyOrders()
        {
            string testCustomerId = "ALFKI"; 

            // LINQ: Consultar órdenes de un cliente
            var orders = await _context.Orders
                .Where(o => o.CustomerId == testCustomerId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        // GET: Store/OrderDetail/5
        public async Task<IActionResult> OrderDetail(short? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            string testCustomerId = "ALFKI";

            // LINQ: Relacionar órdenes, detalles y productos
            var order = await _context.Orders
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .FirstOrDefaultAsync(m => m.OrderId == id && m.CustomerId == testCustomerId);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }
    }
}
