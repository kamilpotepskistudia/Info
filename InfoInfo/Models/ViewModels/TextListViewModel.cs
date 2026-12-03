namespace InfoInfo.Models.ViewModels
{
    // Dane stronicowania i filtrowania listy tekstów
    public class TextListViewModel
    {
        public int TextCount { get; set; }
        public int PageSize { get; set; }
        public int PageNumber { get; set; }

        // Liczba stron potrzebnych do wyświetlenia wszystkich tekstów
        public int PageCount => (int)Math.Ceiling((decimal)TextCount / PageSize);

        // Filtry wybrane przez użytkownika
        public int? Category { get; set; }
        public string? Author { get; set; }
        public string? Phrase { get; set; }
        public string? Keyword { get; set; }

        public TextListViewModel(int pageSize = 5)
        {
            PageSize = pageSize;
        }
    }
}
