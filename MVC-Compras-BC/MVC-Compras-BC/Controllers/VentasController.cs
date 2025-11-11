using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MVC_Compras_BC.Data;
using MVC_Compras_BC.Models;

namespace MVC_Compras_BC.Controllers
{
    public class VentasController : Controller
    {
        private readonly ComprasContext _context;

        public VentasController(ComprasContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var comprasContext = _context.Ventas
                .Include(v => v.Usuario)
                .OrderByDescending(v => v.FechaVenta);

            return View(await comprasContext.ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var venta = await _context.Ventas
                .Include(v => v.Usuario)
                .FirstOrDefaultAsync(m => m.VentaId == id);

            if (venta == null)
            {
                return NotFound();
            }

            var detalles = await _context.DetalleVentas
                .Include(d => d.Producto)
                .Where(d => d.VentaId == id)
                .ToListAsync();

            ViewData["DetallesVenta"] = detalles;

            return View(venta);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var venta = await _context.Ventas
                .Include(v => v.Usuario)
                .FirstOrDefaultAsync(m => m.VentaId == id);
            if (venta == null)
            {
                return NotFound();
            }

            return View(venta);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"EXEC sp_Venta_Eliminar @VentaId = {id}"
            );

            return RedirectToAction(nameof(Index));
        }

        private bool VentaExists(int id)
        {
            return _context.Ventas.Any(e => e.VentaId == id);
        }
    }
}