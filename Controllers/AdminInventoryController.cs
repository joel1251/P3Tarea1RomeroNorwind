using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using nortwind.Data;
using nortwind.Models;

namespace nortwind.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminInventoryController : Controller
    {
        private readonly NortWindContext _context;

        public AdminInventoryController(NortWindContext context)
        {
            _context = context;
        }

        // GET: AdminInventory
        public async Task<IActionResult> Index()
        {
            // LINQ: Todos los productos
            var products = await _context.Products.Include(p => p.Category).ToListAsync();
            return View(products);
        }

        // GET: AdminInventory/LowStock
        public async Task<IActionResult> LowStock()
        {
            // LINQ: Consultar productos con bajo stock (menor o igual a ReorderLevel o menor a 10)
            var products = await _context.Products
                .Include(p => p.Category)
                .Where(p => p.UnitsInStock > 0 && p.UnitsInStock <= (p.ReorderLevel ?? 10))
                .ToListAsync();
            return View("Index", products);
        }

        // GET: AdminInventory/OutOfStock
        public async Task<IActionResult> OutOfStock()
        {
            // LINQ: Consultar productos sin existencias
            var products = await _context.Products
                .Include(p => p.Category)
                .Where(p => p.UnitsInStock == 0)
                .ToListAsync();
            return View("Index", products);
        }

        // GET: AdminInventory/Discontinued
        public async Task<IActionResult> Discontinued()
        {
            // LINQ: Consultar productos descontinuados
            var products = await _context.Products
                .Include(p => p.Category)
                .Where(p => p.Discontinued != 0)
                .ToListAsync();
            return View("Index", products);
        }

        // GET: AdminInventory/UpdateStock/5
        public async Task<IActionResult> UpdateStock(short? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // POST: AdminInventory/UpdateStock/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStock(short id, string operation, int amount)
        {
            if (amount <= 0)
            {
                TempData["ErrorMessage"] = "La cantidad debe ser mayor a cero.";
                return RedirectToAction(nameof(UpdateStock), new { id });
            }

            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            short oldStock = product.UnitsInStock ?? 0;

            if (operation == "increase")
            {
                product.UnitsInStock = (short)(oldStock + amount);
                TempData["SuccessMessage"] = $"Stock incrementado correctamente. Stock anterior: {oldStock} | Stock nuevo: {product.UnitsInStock}";
            }
            else if (operation == "decrease")
            {
                if (amount > oldStock)
                {
                    TempData["ErrorMessage"] = $"No puedes reducir {amount} unidades. Solo hay {oldStock} disponibles.";
                    return RedirectToAction(nameof(UpdateStock), new { id });
                }
                product.UnitsInStock = (short)(oldStock - amount);
                TempData["SuccessMessage"] = $"Stock reducido correctamente. Stock anterior: {oldStock} | Stock nuevo: {product.UnitsInStock}";
            }
            else
            {
                TempData["ErrorMessage"] = "Operación no válida.";
                return RedirectToAction(nameof(UpdateStock), new { id });
            }

            try
            {
                _context.Update(product);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                TempData["ErrorMessage"] = "Error al actualizar la base de datos.";
                return RedirectToAction(nameof(UpdateStock), new { id });
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: AdminInventory/Orders
        public async Task<IActionResult> Orders()
        {
            // LINQ: Consultar órdenes registradas con datos del cliente
            var orders = await _context.Orders
                .Include(o => o.Customer)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }
        
        // GET: AdminInventory/OrderDetail/5
        public async Task<IActionResult> OrderDetail(short? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            // LINQ: Obtener detalles de una orden específica
            var order = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                .FirstOrDefaultAsync(m => m.OrderId == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }
    }
}
