using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RecetarioMVC.Data;
using RecetarioMVC.Helpers;
using RecetarioMVC.Services;
using RecetarioMVC.Services.Pdf;
using RecetarioMVC.ViewModels;

namespace RecetarioMVC.Controllers;

// Index es de consulta (Cocina incluida); el resto exige Admin. El bodeguero no entra
[Authorize(Roles = DbSeeder.AdminYCocina)]
public class RecetasController : Controller
{
    private readonly IRecetaService _recetas;
    private readonly TimeProvider _reloj;

    public RecetasController(IRecetaService recetas, TimeProvider reloj)
    {
        _recetas = recetas;
        _reloj = reloj;
    }

    public async Task<IActionResult> Index(string? busqueda, int? id)
    {
        return View(await ArmarPaginaAsync(busqueda, id));
    }

    /// <summary>La receta en una hoja, con las cantidades de las porciones base.</summary>
    [HttpGet]
    public async Task<IActionResult> Pdf(int id)
    {
        var modelo = await _recetas.ObtenerDetalleAsync(id);
        if (modelo is null)
            return NotFound();

        var pdf = RecetaPdf.Generar(modelo, _reloj.Ahora());
        return File(pdf, "application/pdf", $"{modelo.Codigo}.pdf");
    }

    // El alta abre en modal desde el listado, pero crear una receta es solo el
    // primer paso: al guardar se sigue a la edición, que es donde está el
    // trabajo real (ingredientes y procedimiento)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = DbSeeder.RolAdmin)]
    public async Task<IActionResult> Crear(
        [Bind(Prefix = "Nueva")] RecetaFormViewModel modelo, string? busqueda)
    {
        if (!ModelState.IsValid)
        {
            var pagina = await ArmarPaginaAsync(busqueda, null);
            pagina.Nueva = modelo;
            pagina.ModalAbierto = "modalCrear";
            return View(nameof(Index), pagina);
        }

        var id = await _recetas.CrearAsync(modelo);
        TempData["Exito"] = $"Receta {modelo.Nombre.Trim()} creada. Ahora cargá los ingredientes y el procedimiento.";
        return RedirectToAction(nameof(Editar), new { id });
    }

    [HttpGet]
    [Authorize(Roles = DbSeeder.RolAdmin)]
    public async Task<IActionResult> Editar(int id)
    {
        var modelo = await _recetas.ObtenerDetalleAsync(id);
        if (modelo is null)
            return NotFound();

        await CargarCombosEdicionAsync(id);
        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = DbSeeder.RolAdmin)]
    public async Task<IActionResult> EditarDatos(RecetaFormViewModel datos)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Revisá los datos de la receta: " + string.Join(" ",
                ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Editar), new { id = datos.IdReceta });
        }

        if (!await _recetas.EditarAsync(datos))
            return NotFound();

        TempData["Exito"] = "Datos de la receta actualizados.";
        return RedirectToAction(nameof(Editar), new { id = datos.IdReceta });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = DbSeeder.RolAdmin)]
    public async Task<IActionResult> AgregarIngrediente(IngredienteRecetaFormViewModel nuevoIngrediente)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ",
                ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Editar), new { id = nuevoIngrediente.IdReceta });
        }

        var error = await _recetas.AgregarIngredienteAsync(nuevoIngrediente);
        if (error is null)
            TempData["Exito"] = "Ingrediente agregado.";
        else
            TempData["Error"] = error;

        return RedirectToAction(nameof(Editar), new { id = nuevoIngrediente.IdReceta });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = DbSeeder.RolAdmin)]
    public async Task<IActionResult> QuitarIngrediente(int idReceta, int idIngrediente)
    {
        if (await _recetas.QuitarIngredienteAsync(idReceta, idIngrediente))
            TempData["Exito"] = "Ingrediente quitado.";
        else
            TempData["Error"] = "El ingrediente no está en la receta.";

        return RedirectToAction(nameof(Editar), new { id = idReceta });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = DbSeeder.RolAdmin)]
    public async Task<IActionResult> AgregarPaso(PasoFormViewModel nuevoPaso)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ",
                ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Editar), new { id = nuevoPaso.IdReceta });
        }

        if (!await _recetas.AgregarPasoAsync(nuevoPaso))
            return NotFound();

        TempData["Exito"] = "Paso agregado.";
        return RedirectToAction(nameof(Editar), new { id = nuevoPaso.IdReceta });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = DbSeeder.RolAdmin)]
    public async Task<IActionResult> QuitarPaso(int idProcedimiento, int idReceta)
    {
        if (await _recetas.QuitarPasoAsync(idProcedimiento, idReceta))
            TempData["Exito"] = "Paso quitado.";
        else
            TempData["Error"] = "El paso no existe.";

        return RedirectToAction(nameof(Editar), new { id = idReceta });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = DbSeeder.RolAdmin)]
    public async Task<IActionResult> GuardarCambios(CambiosRecetaFormViewModel cambios)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "No se guardó nada: " + string.Join(" ",
                ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).Distinct());
            return RedirectToAction(nameof(Editar), new { id = cambios.IdReceta });
        }

        var error = await _recetas.GuardarCambiosAsync(cambios);
        if (error is null)
            TempData["Exito"] = "Cambios guardados.";
        else
            TempData["Error"] = error;

        return RedirectToAction(nameof(Editar), new { id = cambios.IdReceta });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = DbSeeder.RolAdmin)]
    public async Task<IActionResult> Eliminar(int id)
    {
        var error = await _recetas.EliminarAsync(id);
        if (error is null)
            TempData["Exito"] = "Receta eliminada.";
        else
            TempData["Error"] = error;

        return RedirectToAction(nameof(Index));
    }

    private async Task<RecetasPaginaViewModel> ArmarPaginaAsync(string? busqueda, int? idElegida)
    {
        await CargarClasificacionesAsync(null);

        // Se muestran en el orden del listado, así la primera es la que queda arriba
        var recetas = (await _recetas.ListarAsync(busqueda, null))
            .OrderBy(r => NombresDeSector.Orden(r.Clasificacion))
            .ThenBy(r => r.Clasificacion)
            .ThenBy(r => r.Nombre)
            .ToList();

        // Si la pedida no está (se eliminó, o la búsqueda la dejó afuera) se abre la primera
        var id = idElegida ?? recetas.FirstOrDefault()?.IdReceta;
        var seleccionada = id is null ? null : await _recetas.ObtenerDetalleAsync(id.Value);
        if (seleccionada is null && recetas.Count > 0)
            seleccionada = await _recetas.ObtenerDetalleAsync(recetas[0].IdReceta);

        return new RecetasPaginaViewModel
        {
            Busqueda = busqueda,
            Recetas = recetas,
            Seleccionada = seleccionada,
            // El modal de alta ya trae el código que le va a tocar
            Nueva = new RecetaFormViewModel { Codigo = await _recetas.GenerarCodigoAsync() }
        };
    }

    private async Task CargarClasificacionesAsync(int? seleccionada)
    {
        var clasificaciones = await _recetas.ListarClasificacionesAsync();
        ViewBag.Clasificaciones = clasificaciones
            .Select(c => new SelectListItem(c.Nombre, c.IdClasificacion.ToString(),
                c.IdClasificacion == seleccionada))
            .ToList();
    }

    private async Task CargarCombosEdicionAsync(int idReceta)
    {
        await CargarClasificacionesAsync(null);
        var ingredientes = await _recetas.ListarIngredientesAsync();
        ViewBag.Ingredientes = ingredientes
            .Select(i => new SelectListItem($"{i.Descripcion} ({i.Unidad.Abreviatura})", i.IdIngrediente.ToString()))
            .ToList();
    }
}
