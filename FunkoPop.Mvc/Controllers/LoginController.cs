using Microsoft.AspNetCore.Mvc;
using FunkoPop.Mvc.Models;

namespace FunkoPop.Mvc.Controllers;

public class LoginController : Controller {
    [HttpGet]
    public IActionResult Index() => View();
    
    [HttpGet]
    public IActionResult Login() => View(new LoginInput());
    
    [HttpGet]
    public IActionResult Registro() => View();
}