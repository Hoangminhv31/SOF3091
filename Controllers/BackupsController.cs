using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DuanNet.Controllers;

[Authorize(Roles = "Admin")]
public class BackupsController : Controller
{
    public IActionResult Index() => View();
}
