using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecetarioMVC.Data;
using RecetarioMVC.Models;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Controllers;

// Una credencial por cuenta; el alta y la edición van en el dorso de cada una
[Authorize(Roles = DbSeeder.RolAdmin)]
public class UsuariosController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UsuariosController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        return View(await ListarAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(CrearUsuarioViewModel modelo)
    {
        if (modelo.Rol is not (DbSeeder.RolAdmin or DbSeeder.RolCocina or DbSeeder.RolBodeguero))
            ModelState.AddModelError(nameof(modelo.Rol), "Elegí un rol válido.");

        if (!ModelState.IsValid)
            return VolverConError(ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage);

        var usuario = new ApplicationUser
        {
            UserName = modelo.Email,
            Email = modelo.Email,
            EmailConfirmed = true,
            Nombre = modelo.Nombre.Trim(),
            Apellido = modelo.Apellido.Trim()
        };

        // Contraseña débil, email repetido: lo dice Identity, no nosotros
        var resultado = await _userManager.CreateAsync(usuario, modelo.Password);
        if (!resultado.Succeeded)
            return VolverConError(resultado.Errors.First().Description);

        await _userManager.AddToRoleAsync(usuario, modelo.Rol);
        TempData["Exito"] = $"Usuario {usuario.NombreCompleto} creado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(EditarUsuarioViewModel modelo)
    {
        var usuario = await _userManager.FindByIdAsync(modelo.Id);
        if (usuario is null)
            return NotFound();

        if (!ModelState.IsValid)
            return VolverConError(ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage);

        // Primero la contraseña: si no sirve, no se guarda nada
        var cambiaClave = !string.IsNullOrEmpty(modelo.Password);
        if (cambiaClave)
        {
            // Sin mails de por medio: el token se genera y se consume acá mismo
            var token = await _userManager.GeneratePasswordResetTokenAsync(usuario);
            var cambio = await _userManager.ResetPasswordAsync(usuario, token, modelo.Password!);
            if (!cambio.Succeeded)
                return VolverConError(cambio.Errors.First().Description);
        }

        usuario.Nombre = modelo.Nombre.Trim();
        usuario.Apellido = modelo.Apellido.Trim();
        await _userManager.UpdateAsync(usuario);

        TempData["Exito"] = cambiaClave ? "Guardado. La contraseña cambió." : "Guardado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(string id)
    {
        if (id == _userManager.GetUserId(User))
        {
            TempData["Error"] = "No podés desactivar tu propio usuario.";
            return RedirectToAction(nameof(Index));
        }

        var usuario = await _userManager.FindByIdAsync(id);
        if (usuario is null)
            return NotFound();

        usuario.Activo = !usuario.Activo;
        await _userManager.UpdateAsync(usuario);

        // El inicio de sesión ya rechaza al usuario inactivo, pero eso no alcanza a quien
        // ya estaba adentro: cambiar el sello invalida las sesiones que tenga abiertas
        if (!usuario.Activo)
            await _userManager.UpdateSecurityStampAsync(usuario);
        TempData["Exito"] = $"Usuario {usuario.NombreCompleto} {(usuario.Activo ? "activado" : "desactivado")}.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult VolverConError(string mensaje)
    {
        TempData["Error"] = mensaje;
        return RedirectToAction(nameof(Index));
    }

    // Administradores, cocina, bodega y al final las cuentas sin rol
    private async Task<List<UsuarioListaViewModel>> ListarAsync()
    {
        var idActual = _userManager.GetUserId(User);
        var usuarios = await _userManager.Users
            .OrderBy(u => u.Apellido).ThenBy(u => u.Nombre)
            .ToListAsync();

        var lista = new List<UsuarioListaViewModel>();
        foreach (var usuario in usuarios)
        {
            var roles = await _userManager.GetRolesAsync(usuario);
            lista.Add(new UsuarioListaViewModel
            {
                Id = usuario.Id,
                Nombre = usuario.Nombre,
                Apellido = usuario.Apellido,
                Email = usuario.Email ?? string.Empty,
                Rol = roles.FirstOrDefault(),
                Activo = usuario.Activo,
                EsUsuarioActual = usuario.Id == idActual
            });
        }

        return lista
            .OrderBy(u => u.Rol switch { DbSeeder.RolAdmin => 0, DbSeeder.RolCocina => 1, DbSeeder.RolBodeguero => 2, _ => 3 })
            .ToList();
    }
}
