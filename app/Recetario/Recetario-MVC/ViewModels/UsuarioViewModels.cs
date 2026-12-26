using System.ComponentModel.DataAnnotations;

namespace RecetarioMVC.ViewModels;

public class CrearUsuarioViewModel
{
    [Required(ErrorMessage = "Ingresá el nombre.")]
    [StringLength(100)]
    [Display(Name = "Nombre")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresá el apellido.")]
    [StringLength(100)]
    [Display(Name = "Apellido")]
    public string Apellido { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresá el email.")]
    [EmailAddress(ErrorMessage = "El email no tiene un formato válido.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresá la contraseña inicial.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña inicial")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Elegí un rol.")]
    [Display(Name = "Rol")]
    public string Rol { get; set; } = string.Empty;
}

public class UsuarioListaViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string NombreCompleto => $"{Nombre} {Apellido}".Trim();
    public string Email { get; set; } = string.Empty;

    /// <summary>Sin rol la cuenta no ve ninguna pantalla.</summary>
    public string? Rol { get; set; }

    public bool Activo { get; set; }
    public bool EsUsuarioActual { get; set; }
}

/// <summary>
/// Lo que se cambia desde el dorso de la credencial. La contraseña es opcional: el sistema no
/// manda mails, así que ponerla acá es la única forma de recuperar una cuenta.
/// </summary>
public class EditarUsuarioViewModel
{
    public string Id { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresá el nombre.")]
    [StringLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresá el apellido.")]
    [StringLength(100)]
    public string Apellido { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    public string? Password { get; set; }
}
