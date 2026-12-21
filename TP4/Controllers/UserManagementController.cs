using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using tp.Models;
using tp.ViewModels;

namespace tp.Controllers;

[Authorize(Roles = "Admin")]
public class UserManagementController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UserManagementController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    // liste des comptes avec e-mail et ville
    public async Task<IActionResult> Index()
    {
        var utilisateurs = await _userManager.Users
            .OrderBy(u => u.Email)
            .Select(u => new UserListItemVm
            {
                Email = u.Email ?? string.Empty,
                City = u.City
            })
            .ToListAsync();

        return View(utilisateurs);
    }
}
