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
    public class ProductosController : Controller
    {
        private readonly ComprasContext _context;

        public ProductosController(ComprasContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var productos = await _context.Productos
                .FromSqlRaw("EXEC sp_Productos_Listar")
                .ToListAsync();
            return View(productos);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var producto = await _context.Productos
                .FromSqlInterpolated($"EXEC sp_Productos_ObtenerPorId {id}")
                .FirstOrDefaultAsync();

            if (producto == null)
            {
                return NotFound();
            }

            return View(producto);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Nombre,Precio,Stock")] Producto producto)
        {
            if (ModelState.IsValid)
            {
                string creadoPor = User.Identity?.Name ?? "SistemaMVC";

                await _context.Database.ExecuteSqlInterpolatedAsync(
                    $@"EXEC sp_Productos_Crear 
                        @Nombre = {producto.Nombre}, 
                        @Precio = {producto.Precio}, 
                        @Stock = {producto.Stock}, 
                        @CreadoPor = {creadoPor}"
                );

                return RedirectToAction(nameof(Index));
            }
            return View(producto);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var producto = await _context.Productos
                .FromSqlInterpolated($"EXEC sp_Productos_ObtenerPorId {id}")
                .FirstOrDefaultAsync();

            if (producto == null)
            {
                return NotFound();
            }
            return View(producto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ProductoId,Nombre,Precio,Stock")] Producto producto)
        {
            if (id != producto.ProductoId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    string modificadoPor = User.Identity?.Name ?? "SistemaMVC";

                    await _context.Database.ExecuteSqlInterpolatedAsync(
                        $@"EXEC sp_Productos_Actualizar 
                            @ProductoId = {producto.ProductoId}, 
                            @Nombre = {producto.Nombre}, 
                            @Precio = {producto.Precio}, 
                            @Stock = {producto.Stock}, 
                            @ModificadoPor = {modificadoPor}"
                    );
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await ProductoExists(producto.ProductoId))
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
            return View(producto);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var producto = await _context.Productos
                .FromSqlInterpolated($"EXEC sp_Productos_ObtenerPorId {id}")
                .FirstOrDefaultAsync();

            if (producto == null)
            {
                return NotFound();
            }

            return View(producto);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"EXEC sp_Productos_Eliminar @ProductoId = {id}"
            );

            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> ProductoExists(int id)
        {
            var producto = await _context.Productos
                .FromSqlInterpolated($"EXEC sp_Productos_ObtenerPorId {id}")
                .FirstOrDefaultAsync();
            return (producto != null);
        }
    }
}