using System;
using System.Linq;
using CodeScout.Core.Git;
using CodeScout.Core.Storage;
using CodeScoutWeb.Models;
using Microsoft.AspNetCore.Mvc;

namespace CodeScoutWeb.Controllers
{
    public class HomeController : Controller
    {
        private readonly IBaselineStorageService _storage;
        private readonly IGitIntegrationService _git;

        public HomeController(IBaselineStorageService storage, IGitIntegrationService git)
        {
            _storage = storage;
            _git = git;
        }

        // Page 1: Showcase & Technical Pitch Page
        public IActionResult Index()
        {
            ViewBag.ActivePage = "Index";
            var gitStatus = _git.CheckRemoteDriftStatus();
            ViewBag.GitStatus = gitStatus;
            return View();
        }

        // Page 2: In-Browser Interactive Studio (Monaco Editor)
        public IActionResult Playground()
        {
            ViewBag.ActivePage = "Playground";
            var contract = _storage.GetContract("/api/orders/checkout");
            var gitStatus = _git.CheckRemoteDriftStatus();
            ViewBag.GitStatus = gitStatus;
            return View(contract);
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
            var store = _storage.GetCurrentStore();
            var total = store.Endpoints.Count;
            var broken = store.Endpoints.Values.Count(e => e.Status != "IN_SYNC");
            var score = total > 0 ? (int)Math.Round(((double)(total - broken) / total) * 100) : 100;

            var report = new ProjectAuditReport
            {
                ProjectName = store.ProjectName,
                IntegrityScore = score,
                ScannedEndpointsCount = total,
                BrokenCount = broken,
                Endpoints = store.Endpoints.Values.Select(e => new EndpointAuditSummary
                {
                    Route = e.Route,
                    ServiceName = e.ServiceName,
                    DtoName = e.DtoName,
                    Version = e.Version,
                    Status = e.Status,
                    ImpactedConsumers = e.ImpactedConsumers
                }).ToList()
            };

            var gitStatus = _git.CheckRemoteDriftStatus();
            ViewBag.GitStatus = gitStatus;

            return View(report);
        }
    }
}
