////using KolevMetal.Models;
////using Microsoft.AspNetCore.Mvc;
////using System.Diagnostics;

////namespace KolevMetal.Controllers
////{
////    public class HomeController : Controller
////    {
////        public IActionResult Index()
////        {
////            return View();
////        }


////        public IActionResult About()
////        {
////            return View();
////        }

////        public IActionResult Services()
////        {
////            return View();
////        }

////        public IActionResult Privacy()
////        {
////            return View();
////        }

////        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
////        public IActionResult Error()
////        {
////            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
////        }
////    }
////}

//using KolevMetal.Data;
//using KolevMetal.Models;
//using KolevMetal.ViewModels.Home;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using System.Diagnostics;

//namespace KolevMetal.Controllers;

//public class HomeController : Controller
//{
//    private readonly ApplicationDbContext context;

//    public HomeController(ApplicationDbContext context)
//    {
//        this.context = context;
//    }

//    public async Task<IActionResult> Index()
//    {
//        var products = await context.Products.AsNoTracking()
//            .Where(p => p.IsActive && p.Category.IsActive)
//            .OrderByDescending(p => p.Id)
//            .Take(4)
//            .Select(p => new HomeProductViewModel
//            {
//                Name = p.Name,
//                Price = p.Price,
//                CategoryName = p.Category.Name,
//                ImageUrl = p.Images.OrderByDescending(i => i.IsMain)
//                    .ThenBy(i => i.SortOrder).ThenBy(i => i.Id)
//                    .Select(i => i.ImagePath).FirstOrDefault()
//            }).ToListAsync();
//        return View(new HomeIndexViewModel { Products = products });
//    }

//    public IActionResult About() => View();
//    public IActionResult Services() => View();
//    public IActionResult Privacy() => View();

//    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
//    public IActionResult Error() => View(new ErrorViewModel
//    {
//        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
//    });
//}


using KolevMetal.Data;
using KolevMetal.Models;
using KolevMetal.ViewModels.Home;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace KolevMetal.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext context;

    public HomeController(ApplicationDbContext context)
    {
        this.context = context;
    }

    public async Task<IActionResult> Index()
    {
        var products = await context.Products.AsNoTracking()
            .Where(p => p.IsActive && p.Category.IsActive)
            .OrderByDescending(p => p.Id)
            .Take(4)
            .Select(p => new HomeProductViewModel
            {
                Name = p.Name,
                Price = p.Price,
                CategoryName = p.Category.Name,
                ImageUrl = p.Images
                    .OrderByDescending(i => i.IsMain)
                    .ThenBy(i => i.SortOrder)
                    .ThenBy(i => i.Id)
                    .Select(i => i.ImagePath)
                    .FirstOrDefault()
            }).ToListAsync();

        return View(new HomeIndexViewModel
        {
            Products = products
        });
    }

    public IActionResult About() => View();

    public IActionResult Services() => View();

    public IActionResult Privacy() => View();

    public IActionResult Terms() => View();

    public IActionResult Delivery() => View();

    public IActionResult Returns() => View();

    public IActionResult Cookies() => View();

    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public IActionResult StatusCodePage(int code)
    {
        if (code < 400 || code > 599)
        {
            code = 404;
        }

        Response.StatusCode = code;

        ViewData["StatusCode"] = code;

        return View("Error", new ErrorViewModel
        {
            RequestId = Activity.Current?.Id
                ?? HttpContext.TraceIdentifier
        });
    }

    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public IActionResult Error()
    {
        Response.StatusCode = 500;

        ViewData["StatusCode"] = 500;

        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id
                ?? HttpContext.TraceIdentifier
        });
    }
}
