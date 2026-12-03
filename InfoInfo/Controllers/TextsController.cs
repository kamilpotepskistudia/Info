using System.Security.Claims;
using InfoInfo.Data;
using InfoInfo.Infrastructure;
using InfoInfo.Models;
using InfoInfo.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InfoInfo.Controllers
{
    public class TextsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _hostEnvironment;

        public TextsController(ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _hostEnvironment = environment;
        }

        // GET: Texts – lista tekstów dla internautów (stronicowanie, filtry, wyszukiwarka)
        public async Task<IActionResult> Index(string Fraza, string Autor, int? Kategoria, string Klucz, int PageNumber = 1)
        {
            var SelectedTexts = _context.Texts
                .Include(t => t.Category)
                .Include(t => t.Author)
                .Where(t => t.Active == true)
                .OrderByDescending(t => t.AddedDate);

            if (Kategoria != null)
            {
                SelectedTexts = (IOrderedQueryable<Text>)SelectedTexts
                    .Where(r => r.CategoryId == Kategoria);
            }
            if (!String.IsNullOrEmpty(Autor))
            {
                SelectedTexts = (IOrderedQueryable<Text>)SelectedTexts
                    .Where(r => r.UserId == Autor);
            }
            if (!String.IsNullOrEmpty(Fraza))
            {
                SelectedTexts = (IOrderedQueryable<Text>)SelectedTexts
                    .Where(r => r.Content.Contains(Fraza));
            }
            if (!String.IsNullOrEmpty(Klucz))
            {
                SelectedTexts = (IOrderedQueryable<Text>)SelectedTexts
                    .Where(r => r.Keywords.Contains(Klucz));
            }

            if (PageNumber < 1)
            {
                PageNumber = 1;
            }

            TextIndexViewModel textIndexViewModel = new()
            {
                TextList = new()
            };

            textIndexViewModel.TextList.TextCount = await SelectedTexts.CountAsync();
            textIndexViewModel.TextList.PageNumber = PageNumber;
            textIndexViewModel.TextList.Author = Autor;
            textIndexViewModel.TextList.Phrase = Fraza;
            textIndexViewModel.TextList.Category = Kategoria;
            textIndexViewModel.TextList.Keyword = Klucz;

            textIndexViewModel.Texts = await SelectedTexts
                .Skip((PageNumber - 1) * textIndexViewModel.TextList.PageSize)
                .Take(textIndexViewModel.TextList.PageSize)
                .ToListAsync();

            // Dane do list rozwijalnych wyszukiwarki
            ViewData["Category"] = new SelectList(_context.Categories
                .Where(c => c.Active == true)
                .OrderBy(c => c.Name),
                "CategoryId", "Name", Kategoria);

            // Autorzy, którzy opublikowali jakieś teksty (bez powtórzeń)
            ViewData["Author"] = new SelectList(await _context.Users
                .Where(u => u.Texts.Any(t => t.Active))
                .OrderBy(u => u.LastName)
                .ToListAsync(),
                "Id", "FullName", Autor);

            // Lista niepowtarzających się słów kluczowych (Dla zainteresowanych)
            var tags = _context.Texts
                .AsEnumerable()
                .Where(t => !string.IsNullOrEmpty(t.Keywords))
                .SelectMany(t => t.Keywords.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                .Select(k => k.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(k => k)
                .ToList();
            ViewData["Keyword"] = tags;

            return View(textIndexViewModel);
        }

        // GET: Texts/List – tabela tekstów dla administratora
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> List()
        {
            var texts = _context.Texts
                .Include(t => t.Category)
                .Include(t => t.Author)
                .OrderByDescending(t => t.AddedDate)
                .AsNoTracking();
            return View(await texts.ToListAsync());
        }

        // GET: Texts/Details/5 – pojedynczy tekst z opiniami
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var selectedText = await _context.Texts
                .Include(t => t.Category)
                .Include(t => t.Author)
                .Include(t => t.Opinions)
                    .ThenInclude(c => c.Author)
                .Where(t => t.Active == true && t.TextId == id)
                .FirstOrDefaultAsync();

            if (selectedText == null)
            {
                return NotFound();
            }

            TextWithOpinions textWithOpinions = new()
            {
                SelectedText = selectedText,
                ReadingTime = (int)Math.Ceiling((double)selectedText.Content.Length / 1400),
                CommentsCount = selectedText.Opinions.Count,
                NewOpinion = new()
                {
                    TextId = selectedText.TextId,
                    UserId = User.FindFirstValue(ClaimTypes.NameIdentifier),
                    Text = selectedText
                }
            };

            textWithOpinions.RatingsCount = textWithOpinions.CommentsCount > 0
                ? selectedText.Opinions.Count(x => x.Rating != null && x.Rating != Rating.Unrated) : 0;

            textWithOpinions.AverageRating = textWithOpinions.RatingsCount > 0
                ? (float)selectedText.Opinions
                    .Where(x => x.Rating != null && x.Rating != Rating.Unrated)
                    .Average(x => (int)x.Rating!) : 0f;

            textWithOpinions.Description = Variety.Phrase("komentarz", "komentarze", "komentarzy",
                textWithOpinions.CommentsCount);

            return View(textWithOpinions);
        }

        // GET: Texts/Create
        [Authorize(Roles = "admin, author")]
        public IActionResult Create()
        {
            ViewData["CategoryId"] = new SelectList(_context.Categories.Where(c => c.Active), "CategoryId", "Name");
            return View(new Text());
        }

        // POST: Texts/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "admin, author")]
        public async Task<IActionResult> Create([Bind("TextId,Title,Summary,Keywords,Content,Active,CategoryId")] Text text, IFormFile? picture)
        {
            if (ModelState.IsValid)
            {
                if (picture != null && picture.Length > 0)
                {
                    var allowedTypes = new[] { "image/jpeg", "image/png", "image/gif", "image/webp" };
                    if (!allowedTypes.Contains(picture.ContentType))
                    {
                        ModelState.AddModelError("Graphic", "Niedozwolony typ pliku");
                        ViewData["CategoryId"] = new SelectList(_context.Categories.Where(c => c.Active), "CategoryId", "Name", text.CategoryId);
                        return View(text);
                    }
                    else
                    {
                        ImageFileUpload imageFileResult = new(_hostEnvironment);
                        FileSendResult fileSendResult = imageFileResult.SendFile(picture, "img", 600);
                        if (fileSendResult.Success)
                        {
                            text.Graphic = fileSendResult.Name;
                        }
                        else
                        {
                            ModelState.AddModelError("Graphic", fileSendResult.Error ?? "Błąd przesyłania pliku.");
                            ViewData["CategoryId"] = new SelectList(_context.Categories.Where(c => c.Active), "CategoryId", "Name", text.CategoryId);
                            return View(text);
                        }
                    }
                }

                text.UserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                text.AddedDate = DateTime.Now;
                _context.Add(text);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["CategoryId"] = new SelectList(_context.Categories.Where(c => c.Active), "CategoryId", "Name", text.CategoryId);
            return View(text);
        }

        // GET: Texts/Edit/5 – tylko autor tekstu lub administrator
        [Authorize(Roles = "admin, author")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var text = await _context.Texts.FindAsync(id);
            if (text == null)
            {
                return NotFound();
            }

            if (string.Compare(User.FindFirstValue(ClaimTypes.NameIdentifier), text.UserId) == 0 || User.IsInRole("admin"))
            {
                ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "Name", text.CategoryId);
                ViewData["Author"] = text.UserId;
                return View(text);
            }
            else
            {
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Texts/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "admin, author")]
        public async Task<IActionResult> Edit(int textid, [Bind("TextId,Title,Summary,Keywords,Content,Graphic,Active,CategoryId")] Text text, IFormFile? picture)
        {
            if (textid != text.TextId)
            {
                return NotFound();
            }

            // Dane autora i data dodania pobierane są z bazy – nie z formularza
            var original = await _context.Texts.AsNoTracking()
                .Where(t => t.TextId == textid)
                .Select(t => new { t.UserId, t.AddedDate })
                .FirstOrDefaultAsync();
            if (original == null)
            {
                return NotFound();
            }
            if (string.Compare(User.FindFirstValue(ClaimTypes.NameIdentifier), original.UserId) != 0 && !User.IsInRole("admin"))
            {
                return RedirectToAction(nameof(Index));
            }
            text.UserId = original.UserId;
            text.AddedDate = original.AddedDate;

            if (ModelState.IsValid)
            {
                // zapisanie obrazka i przeskalowanej kopii
                if (picture != null && picture.Length > 0)
                {
                    ImageFileUpload imageFileResult = new(_hostEnvironment);
                    FileSendResult fileSendResult = imageFileResult.SendFile(picture, "img", 600);
                    if (fileSendResult.Success)
                    {
                        text.Graphic = fileSendResult.Name;
                    }
                    else
                    {
                        ViewBag.ErrorMessage = "Wybrany plik nie jest obrazkiem!";
                        ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "Name", text.CategoryId);
                        ViewData["Author"] = text.UserId;
                        return View(text);
                    }
                }

                try
                {
                    _context.Update(text);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TextExists(text.TextId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Details), new { id = text.TextId });
            }
            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "Name", text.CategoryId);
            ViewData["Author"] = text.UserId;
            return View(text);
        }

        // GET: Texts/Delete/5
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var text = await _context.Texts
                .Include(t => t.Category)
                .Include(t => t.Author)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.TextId == id);
            if (text == null)
            {
                return NotFound();
            }

            return View(text);
        }

        // POST: Texts/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var text = await _context.Texts.FindAsync(id);
            if (text != null)
            {
                _context.Texts.Remove(text);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(List));
        }

        private bool TextExists(int id)
        {
            return _context.Texts.Any(e => e.TextId == id);
        }
    }
}
