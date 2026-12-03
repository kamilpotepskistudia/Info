namespace InfoInfo.Models.ViewModels
{
    // Model widoku strony głównej – kategorie i autorzy
    public class HomeDataVM
    {
        public IEnumerable<Category>? DisplayCategories { get; set; }
        public IEnumerable<AppUser>? Authors { get; set; }
    }
}
