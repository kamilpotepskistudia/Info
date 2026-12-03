using System.Security.Claims;
using InfoInfo.Data;
using InfoInfo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InfoInfo.Controllers
{
    public class OpinionsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OpinionsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Opinions lub Opinions/Index/5 (opinie wybranego tekstu)
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> Index(int? id)
        {
            if (id == null)
            {
                var allOpinions = _context.Opinions
                    .Include(o => o.Author)
                    .Include(o => o.Text)
                    .AsNoTracking();
                return View(await allOpinions.ToListAsync());
            }
            else
            {
                var filteredOpinions = _context.Opinions
                    .Include(o => o.Author)
                    .Include(o => o.Text)
                    .Where(o => o.TextId == id)
                    .AsNoTracking();
                return View(await filteredOpinions.ToListAsync());
            }
        }

        // GET: Opinions/Details/5
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var opinion = await _context.Opinions
                .Include(o => o.Author)
                .Include(o => o.Text)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.OpinionId == id);
            if (opinion == null)
            {
                return NotFound();
            }

            return View(opinion);
        }

        // GET: Opinions/Create/5 – dodawanie opinii do tekstu o podanym id
        [Authorize]
        public IActionResult Create(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            Text? text = _context.Texts.Find(id);
            if (text == null)
            {
                return BadRequest();
            }

            var opinion = new Opinion
            {
                TextId = text.TextId,
                UserId = User.FindFirstValue(ClaimTypes.NameIdentifier),
                Text = text
            };

            ViewData["TextTitle"] = text.Title;
            return View(opinion);
        }

        // POST: Opinions/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> Create([Bind("OpinionId,Comment,Rating,TextId")] Opinion opinion)
        {
            opinion.UserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            opinion.AddedDate = DateTime.Now;
            await RemoveOwnRatingAsync(opinion);

            if (ModelState.IsValid)
            {
                _context.Add(opinion);
                await _context.SaveChangesAsync();
                return RedirectToAction("Details", "Texts", new { id = opinion.TextId }, "comments");
            }

            opinion.Text = await _context.Texts.FindAsync(opinion.TextId);
            ViewData["TextTitle"] = opinion.Text?.Title;
            return View(opinion);
        }

        // POST: Opinions/CreatePartial – opinia dodawana w oknie modalnym
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> CreatePartial([Bind("OpinionId,Comment,Rating,TextId")] Opinion opinion)
        {
            opinion.UserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            opinion.AddedDate = DateTime.Now;
            await RemoveOwnRatingAsync(opinion);

            if (ModelState.IsValid)
            {
                _context.Add(opinion);
                await _context.SaveChangesAsync();
            }
            else
            {
                TempData["OpinionError"] = string.Join(" ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage));
            }

            return RedirectToAction("Details", "Texts", new { id = opinion.TextId }, "comments");
        }

        // GET: Opinions/Edit/5
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var opinion = await _context.Opinions.FindAsync(id);
            if (opinion == null)
            {
                return NotFound();
            }
            return View(opinion);
        }

        // POST: Opinions/Edit/5 – administrator może zmienić wyłącznie treść opinii
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> Edit(int id, [Bind("OpinionId,Comment")] Opinion opinion)
        {
            if (id != opinion.OpinionId)
            {
                return NotFound();
            }

            var opinionToUpdate = await _context.Opinions.FindAsync(id);
            if (opinionToUpdate == null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                opinionToUpdate.Comment = opinion.Comment;
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(opinionToUpdate);
        }

        // GET: Opinions/Delete/5
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var opinion = await _context.Opinions
                .Include(o => o.Author)
                .Include(o => o.Text)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.OpinionId == id);
            if (opinion == null)
            {
                return NotFound();
            }

            return View(opinion);
        }

        // POST: Opinions/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var opinion = await _context.Opinions.FindAsync(id);
            if (opinion != null)
            {
                _context.Opinions.Remove(opinion);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // Autor tekstu może komentować, ale nie może oceniać własnego tekstu
        private async Task RemoveOwnRatingAsync(Opinion opinion)
        {
            var textAuthorId = await _context.Texts
                .Where(t => t.TextId == opinion.TextId)
                .Select(t => t.UserId)
                .FirstOrDefaultAsync();
            if (textAuthorId != null && textAuthorId == opinion.UserId)
            {
                opinion.Rating = null;
            }
        }
    }
}
