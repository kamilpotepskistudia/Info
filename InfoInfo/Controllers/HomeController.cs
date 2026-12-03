using System.Diagnostics;
using InfoInfo.Data;
using InfoInfo.Models;
using InfoInfo.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InfoInfo.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            HomeDataVM homeData = new();

            // Aktywne kategorie przeznaczone do wyświetlania na stronie głównej
            homeData.DisplayCategories = await _context.Categories
                .Where(c => c.Active == true && c.Display == true)
                .AsNoTracking()
                .ToListAsync();

            // Autorzy tekstów (bez powtórzeń)
            homeData.Authors = await _context.Users
                .Where(u => u.Texts.Any())
                .AsNoTracking()
                .ToListAsync();

            return View(homeData);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
