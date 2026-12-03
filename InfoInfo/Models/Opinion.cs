using System.ComponentModel.DataAnnotations;

namespace InfoInfo.Models
{
    public class Opinion
    {
        public int OpinionId { get; set; }

        [Required(ErrorMessage = "Proszę podać treść komentarza.")]
        [Display(Name = "Treść komentarza:")]
        [DataType(DataType.MultilineText)]
        [MinLength(3,
            ErrorMessage = "Komentarz musi mieć co najmniej 3 znaki.")]
        [MaxLength(1000,
            ErrorMessage = "Komentarz nie może przekraczać 1000 znaków.")]
        public string Comment { get; set; } = string.Empty;

        [Display(Name = "Data dodania:")]
        [DataType(DataType.DateTime)]
        [DisplayFormat(
            DataFormatString = "{0:dd.MM.yyyy HH:mm}",
            ApplyFormatInEditMode = true)]
        public DateTime AddedDate { get; set; } = DateTime.UtcNow;

        [Display(Name = "Ocena tekstu:")]
        [Range(0, 5, ErrorMessage = "Proszę wybrać ocenę od 0 do 5")]
        public Rating? Rating { get; set; }

        // Komentowany tekst – relacja wymagana (klucz obcy TextId)
        [Display(Name = "Komentowany tekst:")]
        public int TextId { get; set; }

        // W dokumencie: public Text Text { get; set; } = null!;
        // Typ dopuszczający null jest konieczny, bo w .NET 8 właściwość nie-nullowalna
        // jest automatycznie wymagana i formularz dodawania opinii nie przechodziłby walidacji.
        public Text? Text { get; set; }

        // Autor komentarza – relacja opcjonalna
        [Display(Name = "Autor komentarza:")]
        public string? UserId { get; set; }

        public AppUser? Author { get; set; }
    }

    public enum Rating
    {
        [Display(Name = "Brak")]
        Unrated = 0,

        [Display(Name = "Nieprzydatny")]
        Useless = 1,

        [Display(Name = "Słaby")]
        Poor = 2,

        [Display(Name = "Przeciętny")]
        Average = 3,

        [Display(Name = "Dobry")]
        Good = 4,

        [Display(Name = "Świetny")]
        Excellent = 5
    }
}
