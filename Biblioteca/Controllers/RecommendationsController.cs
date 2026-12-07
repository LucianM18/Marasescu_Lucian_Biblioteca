
using Biblioteca.Services;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Controllers
{
    public class RecommendationsController(RecommendationService recommendations)
        : Controller
    {
        public async Task<IActionResult> Index(int userId = 1)
        {
            var results = await recommendations.RecommendAsync(userId, 5);
            var top = results
                .Select(r => new Recommendation(r.Title, r.Score))
                .ToList();

            ViewBag.UserId = userId;

            return View(top);
        }
    }

    public record Recommendation(string Title, float Score);
}
