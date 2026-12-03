#nullable disable

using System.ComponentModel.DataAnnotations;
using InfoInfo.Infrastructure;
using InfoInfo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace InfoInfo.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class ProfileModel : PageModel
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly IWebHostEnvironment _hostEnvironment;

        // Awatary do wyboru zamiast własnego zdjęcia
        public static readonly string[] Avatars = { "man.png", "woman.png" };

        public ProfileModel(
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager,
            IWebHostEnvironment environment)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _hostEnvironment = environment;
        }

        [Display(Name = "Login (e-mail)")]
        public string Username { get; set; }

        [TempData]
        public string StatusMessage { get; set; }

        [BindProperty]
        public InputModel Input { get; set; }

        public class InputModel
        {
            [Phone]
            [Display(Name = "Numer telefonu")]
            [StringLength(9, ErrorMessage = "Wprowadź tylko 9 cyfr bez zbędnych znaków i odstępów.")]
            [RegularExpression(@"^[0-9]{9}$", ErrorMessage = "W numerze telefonu mogą występować wyłącznie cyfry.")]
            public string PhoneNumber { get; set; }

            // imię użytkownika
            [Required(ErrorMessage = "Należy podać imię użytkownika.")]
            [Display(Name = "Imię użytkownika")]
            [MaxLength(20, ErrorMessage = "Imię użytkownika nie może być dłuższe niż {1} znaków.")]
            public string FirstName { get; set; }

            // nazwisko użytkownika
            [Display(Name = "Nazwisko użytkownika")]
            [MaxLength(50, ErrorMessage = "Nazwisko użytkownika nie może być dłuższe niż {1} znaków.")]
            public string LastName { get; set; }

            // informacje o użytkowniku
            [Display(Name = "Informacja o użytkowniku")]
            [MaxLength(255, ErrorMessage = "Informacja o użytkowniku nie może być dłuższa niż {1} znaków.")]
            public string Information { get; set; }

            // fotografia użytkownika
            [Display(Name = "Awatar lub fotografia użytkownika")]
            [MaxLength(128, ErrorMessage = "Nazwa pliku nie może być dłuższa niż {1} znaków.")]
            public string Photo { get; set; }
        }

        private async Task LoadAsync(AppUser user)
        {
            var userName = await _userManager.GetUserNameAsync(user);
            var phoneNumber = await _userManager.GetPhoneNumberAsync(user);

            Username = userName;

            Input = new InputModel
            {
                PhoneNumber = phoneNumber,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Information = user.Information,
                Photo = user.Photo
            };
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound($"Nie można odczytać danych użytkownika o identyfikatorze '{_userManager.GetUserId(User)}'.");
            }

            await LoadAsync(user);
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(IFormFile picture, string avatar)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound($"Nie można odczytać danych użytkownika o identyfikatorze '{_userManager.GetUserId(User)}'.");
            }

            if (!ModelState.IsValid)
            {
                Username = await _userManager.GetUserNameAsync(user);
                Input.Photo = user.Photo;
                return Page();
            }

            var phoneNumber = await _userManager.GetPhoneNumberAsync(user);
            if (Input.PhoneNumber != phoneNumber)
            {
                var setPhoneResult = await _userManager.SetPhoneNumberAsync(user, Input.PhoneNumber);
                if (!setPhoneResult.Succeeded)
                {
                    StatusMessage = "Nieoczekiwany błąd podczas uaktualniania numeru telefonu.";
                    return RedirectToPage();
                }
            }

            if (Input.FirstName != user.FirstName)
            {
                user.FirstName = Input.FirstName;
            }

            if (Input.LastName != user.LastName)
            {
                user.LastName = Input.LastName;
            }

            if (Input.Information != user.Information)
            {
                user.Information = Input.Information;
            }

            // Zdjęcie przesłane z dysku ma pierwszeństwo przed wybranym awatarem
            if (picture != null && picture.Length > 0)
            {
                ImageFileUpload imageFileResult = new(_hostEnvironment);
                FileSendResult fileSendResult = imageFileResult.SendFile(picture, "photo", 300);
                if (fileSendResult.Success)
                {
                    user.Photo = fileSendResult.Name;
                }
                else
                {
                    ModelState.AddModelError(string.Empty, fileSendResult.Error ?? "Wybrany plik nie jest obrazkiem!");
                    Username = await _userManager.GetUserNameAsync(user);
                    Input.Photo = user.Photo;
                    return Page();
                }
            }
            else if (!string.IsNullOrEmpty(avatar) && Avatars.Contains(avatar))
            {
                user.Photo = avatar;
            }

            await _userManager.UpdateAsync(user);
            await _signInManager.RefreshSignInAsync(user);
            StatusMessage = "Twój profil został uaktualniony";
            return RedirectToPage();
        }
    }
}
