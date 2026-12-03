namespace InfoInfo.Models.ViewModels
{
    // Model widoku listy tekstów dla internautów (Texts/Index)
    public class TextIndexViewModel
    {
        public IEnumerable<Text>? Texts { get; set; }
        public TextListViewModel? TextList { get; set; }
    }
}
