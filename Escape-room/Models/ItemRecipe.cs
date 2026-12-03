namespace Escape_room.Models
{
    // Combining two inventory items gives a third one (key + string = key on a string).
    public class ItemRecipe
    {
        public int Id { get; set; }
        public int QuestId { get; set; }
        public Quest Quest { get; set; } = null!;
        public int ItemAId { get; set; }
        public Item ItemA { get; set; } = null!;
        public int ItemBId { get; set; }
        public Item ItemB { get; set; } = null!;
        public int ResultItemId { get; set; }
        public Item ResultItem { get; set; } = null!;
    }
}
