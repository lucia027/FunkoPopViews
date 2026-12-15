using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;

namespace FunkoPop.Mvc.Pages;

[OutputCache(PolicyName = "acerca")]
public class AcercaDeModel : PageModel {
    public void OnGet() { }
}
