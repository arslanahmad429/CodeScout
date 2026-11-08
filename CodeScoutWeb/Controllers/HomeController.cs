using CodeScoutWeb.Models;
using CodeScoutWeb.Services;
using Microsoft.AspNetCore.Mvc;

namespace CodeScoutWeb.Controllers
{
    public class HomeController : Controller
    {
        private readonly IContractRegistryService _registry;
        private readonly IContractDiffEngine _diffEngine;

        public HomeController(IContractRegistryService registry, IContractDiffEngine diffEngine)
        {
            _registry = registry;
            _diffEngine = diffEngine;
        }

        // Page 1: Showcase & Technical Pitch Page
        public IActionResult Index()
        {
            ViewBag.ActivePage = "Index";
            return View();
        }

        // Page 2: In-Browser Interactive Studio (Monaco Editor)
        public IActionResult Playground()
        {
            ViewBag.ActivePage = "Playground";
            var defaultContract = _registry.GetContract("/api/orders/checkout");
            return View(defaultContract);
        }

        // Page 3: Marketplace & Extension Gateway
        public IActionResult Extensions()
        {
            ViewBag.ActivePage = "Extensions";
            return View();
        }

        // Page 4: System Architecture Topology & Full Audit Dashboard
        public IActionResult Audit()
        {
            ViewBag.ActivePage = "Audit";
            var report = _diffEngine.RunFullAudit();
            return View(report);
        }
    }
}
