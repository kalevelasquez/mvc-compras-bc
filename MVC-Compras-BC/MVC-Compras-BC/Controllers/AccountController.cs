using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MVC_Compras_BC.Data;
using MVC_Compras_BC.Models.ViewModels;
using System.Security.Claims;
using System.Security.Cryptography;

namespace MVC_Compras_BC.Controllers
{
    public class AccountController : Controller
    {
        private readonly ComprasContext _context;

        public AccountController(ComprasContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login(string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (ModelState.IsValid)
            {
                var usuario = await _context.Usuarios
                    .Include(u => u.Rol)
                    .FirstOrDefaultAsync(u => u.Email == model.Email && u.Activo == true);

                if (usuario != null && VerifyPassword(usuario.Contrasena, model.Contrasena))
                {
                    var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.NameIdentifier, usuario.UsuarioId.ToString()),
                        new Claim(ClaimTypes.Name, usuario.NombreCompleto),
                        new Claim(ClaimTypes.Email, usuario.Email),
                        new Claim(ClaimTypes.Role, usuario.Rol.NombreRol)
                    };

                    var claimsIdentity = new ClaimsIdentity(claims, "CookieAuth");
                    var authProperties = new AuthenticationProperties
                    {
                        IsPersistent = model.Recordarme,
                        ExpiresUtc = model.Recordarme ? DateTime.UtcNow.AddDays(30) : (DateTime?)null
                    };

                    await HttpContext.SignInAsync("CookieAuth", new ClaimsPrincipal(claimsIdentity), authProperties);

                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    {
                        return Redirect(returnUrl);
                    }
                    else
                    {
                        return RedirectToAction("Index", "Home");
                    }
                }

                ModelState.AddModelError(string.Empty, "Email, contraseña o estado incorrectos.");
            }
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("CookieAuth");
            return RedirectToAction("Index", "Home");
        }


        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                var emailExistente = await _context.Usuarios
                    .AnyAsync(u => u.Email == model.Email);

                if (emailExistente)
                {
                    ModelState.AddModelError("Email", "El correo electrónico ya está registrado.");
                    return View(model);
                }

                int idRolCliente = 2;

                string contrasenaHash = HashPassword(model.Contrasena);

                await _context.Database.ExecuteSqlInterpolatedAsync(
                    $@"EXEC sp_Usuarios_Crear 
                        @Email = {model.Email}, 
                        @Contrasena = {contrasenaHash}, 
                        @NombreCompleto = {model.NombreCompleto}, 
                        @RolId = {idRolCliente}, 
                        @Activo = 1, 
                        @CreadoPor = 'AutoRegistro'"
                );

                return RedirectToAction("Login", "Account");
            }
            return View(model);
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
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