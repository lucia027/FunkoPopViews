using Microsoft.AspNetCore.Mvc;
using FunkoPop.Mvc.Models;
using FunkoPop.Shared.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization; 

namespace FunkoPop.Mvc.Controllers;

public class LoginController(SignInManager<AppUser> signInManager, UserManager<AppUser> userManager) : Controller {
    
    [HttpGet]
    public IActionResult Index() => View();
        
    [HttpGet]
    public IActionResult Login() => View(new LoginInput());
    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginInput input) {
        if (!ModelState.IsValid) return View(input);

        var resultado = await signInManager.PasswordSignInAsync(
            input.Email,
            input.Password,
            isPersistent: false,
            lockoutOnFailure: false);

        if (resultado.Succeeded) return RedirectToAction("Index", "Funkos");
        ModelState.AddModelError(string.Empty, "El correo o la clave no son correctos");
        return View(input);
    }
    
    [HttpGet]
    public IActionResult Registro() => View(new RegistroInput());
    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registro(RegistroInput input) {
        if (!ModelState.IsValid) return View(input);

        var usuario = new AppUser {
            Nombre = input.Nombre,
            Apellidos = input.Apellidos,
            UserName = input.Email,
            Email = input.Email
        };

        var resultado = await userManager.CreateAsync(usuario, input.Password);

        if (!resultado.Succeeded) {
            foreach (var error in resultado.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(input);
        }
        
        var resultadoRol = await userManager.AddToRoleAsync(usuario, "USER");                                                                                                       
        if (!resultadoRol.Succeeded)
        {
            foreach (var error in resultadoRol.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(input);
        }

        await signInManager.SignInAsync(usuario, isPersistent: false);
        return RedirectToAction("Index", "Funkos");
    }
    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Salir() {
        await signInManager.SignOutAsync();
        return RedirectToAction(nameof(Index));
    }
    
    [HttpGet]
    [Authorize]
    public IActionResult MiCuenta() => View();  
    
    [HttpGet]
    [Authorize]
    public IActionResult ChangePassword() {
        return View();
    }
    
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword) {
        var usuario = await userManager.GetUserAsync(User);
        if (usuario is null) return RedirectToAction(nameof(Login));
        
        if (string.IsNullOrWhiteSpace(currentPassword) || string.IsNullOrWhiteSpace(newPassword)) {
            TempData["Error"] = "Todos los campos son obligatorios";
            return View();
        }
        if (newPassword != confirmPassword) {
            TempData["Error"] = "Las contraseñas no coinciden";
            return View();
        }
        if (newPassword.Length < 8) {
            TempData["Error"] = "La contraseña debe tener al menos 8 caracteres";
            return View();
        }
        
        var resultado = await userManager.ChangePasswordAsync(usuario, currentPassword, newPassword);
        if (resultado.Succeeded) {
            TempData["Success"] = "Contraseña cambiada correctamente";
            return RedirectToAction(nameof(MiCuenta));
        }
        TempData["Error"] = "Error al cambiar la contraseña: " + string.Join(", ", resultado.Errors.Select(e => e.Description));        
        
        return View();
    }
    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
