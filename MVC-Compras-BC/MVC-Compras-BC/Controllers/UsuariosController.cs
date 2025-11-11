using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MVC_Compras_BC.Data;
using MVC_Compras_BC.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;


namespace MVC_Compras_BC.Controllers
{
    public class UsuariosController : Controller
    {
        private readonly ComprasContext _context;

        public UsuariosController(ComprasContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var usuarios = await _context.Usuarios
                .FromSqlRaw("EXEC sp_Usuarios_Listar")
                .Include(u => u.Rol)
                .ToListAsync();
            return View(usuarios);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var usuario = await _context.Usuarios
                .FromSqlInterpolated($"EXEC sp_Usuarios_ObtenerPorId {id}")
                .Include(u => u.Rol)
                .FirstOrDefaultAsync();

            if (usuario == null)
            {
                return NotFound();
            }

            return View(usuario);
        }

        public IActionResult Create()
        {
            ViewData["RolId"] = new SelectList(_context.RolesUsuarios, "RolId", "NombreRol");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Email,Contrasena,NombreCompleto,RolId,Activo")] Usuario usuario)
        {
            if (ModelState.IsValid)
            {
                // Esta llamada ahora usa la función de Hashing nativa
                usuario.Contrasena = HashPassword(usuario.Contrasena);

                string creadoPor = User.Identity?.Name ?? "SistemaMVC";

                await _context.Database.ExecuteSqlInterpolatedAsync(
                    $@"EXEC sp_Usuarios_Crear 
                        @Email = {usuario.Email}, 
                        @Contrasena = {usuario.Contrasena}, 
                        @NombreCompleto = {usuario.NombreCompleto}, 
                        @RolId = {usuario.RolId}, 
                        @Activo = {usuario.Activo}, 
                        @CreadoPor = {creadoPor}"
                );

                return RedirectToAction(nameof(Index));
            }

            ViewData["RolId"] = new SelectList(_context.RolesUsuarios, "RolId", "NombreRol", usuario.RolId);
            return View(usuario);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var usuario = await _context.Usuarios
                .FromSqlInterpolated($"EXEC sp_Usuarios_ObtenerPorId {id}")
                .FirstOrDefaultAsync();

            if (usuario == null)
            {
                return NotFound();
            }

            ViewData["RolId"] = new SelectList(_context.RolesUsuarios, "RolId", "NombreRol", usuario.RolId);
            return View(usuario);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("UsuarioId,Email,NombreCompleto,RolId,Activo")] Usuario usuario)
        {
            if (id != usuario.UsuarioId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    string modificadoPor = User.Identity?.Name ?? "SistemaMVC";

                    await _context.Database.ExecuteSqlInterpolatedAsync(
                        $@"EXEC sp_Usuarios_Actualizar 
                            @UsuarioId = {usuario.UsuarioId}, 
                            @Email = {usuario.Email}, 
                            @NombreCompleto = {usuario.NombreCompleto}, 
                            @RolId = {usuario.RolId}, 
                            @Activo = {usuario.Activo}, 
                            @ModificadoPor = {modificadoPor}"
                    );
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await UsuarioExists(usuario.UsuarioId))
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

            ViewData["RolId"] = new SelectList(_context.RolesUsuarios, "RolId", "NombreRol", usuario.RolId);
            return View(usuario);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var usuario = await _context.Usuarios
                .FromSqlInterpolated($"EXEC sp_Usuarios_ObtenerPorId {id}")
                .Include(u => u.Rol)
                .FirstOrDefaultAsync();

            if (usuario == null)
            {
                return NotFound();
            }

            return View(usuario);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"EXEC sp_Usuarios_Eliminar @UsuarioId = {id}"
            );

            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> UsuarioExists(int id)
        {
            var usuario = await _context.Usuarios
                .FromSqlInterpolated($"EXEC sp_Usuarios_ObtenerPorId {id}")
                .FirstOrDefaultAsync();
            return (usuario != null);
        }


        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 10000;
        private string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256);
            byte[] hash = pbkdf2.GetBytes(HashSize);

            byte[] combinedBytes = new byte[SaltSize + HashSize];
            Buffer.BlockCopy(salt, 0, combinedBytes, 0, SaltSize);
            Buffer.BlockCopy(hash, 0, combinedBytes, SaltSize, HashSize);

            return Convert.ToBase64String(combinedBytes);
        }
        private bool VerifyPassword(string hashGuardado, string passwordIngresada)
        {
            try
            {
                byte[] combinedBytes = Convert.FromBase64String(hashGuardado);

                byte[] salt = new byte[SaltSize];
                Buffer.BlockCopy(combinedBytes, 0, salt, 0, SaltSize);

                byte[] hash = new byte[HashSize];
                Buffer.BlockCopy(combinedBytes, SaltSize, hash, 0, HashSize);

                var pbkdf2 = new Rfc2898DeriveBytes(passwordIngresada, salt, Iterations, HashAlgorithmName.SHA256);
                byte[] hashToCompare = pbkdf2.GetBytes(HashSize);

                return CryptographicOperations.FixedTimeEquals(hash, hashToCompare);
            }
            catch
            {
                return false;
            }
        }
    }
}