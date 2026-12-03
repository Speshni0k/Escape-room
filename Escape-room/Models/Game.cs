using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Escape_room.Models
{
    public class Quest
    {
        public int Id { get; set; }
        [MaxLength(200)] public required string Title { get; set; }
        public string? Description { get; set; }
        [MaxLength(500)] public string? CoverImageUrl { get; set; }
        public int TimeLimitMinutes { get; set; } = 30;
        public int HintPenaltySeconds { get; set; } = 120;
        public bool IsPublished { get; set; }

        public List<Room> Rooms { get; set; } = [];
        public List<Item> Items { get; set; } = [];
    }

    public class Room
    {
        public int Id { get; set; }
        public int QuestId { get; set; }
        public Quest Quest { get; set; } = null!;
        public int Order { get; set; }
        [MaxLength(200)] public required string Title { get; set; }
        public string? Story { get; set; }
        [MaxLength(500)] public required string ImageUrl { get; set; }
        public string? Hint1 { get; set; }
        public string? Hint2 { get; set; }

        public List<Zone> Zones { get; set; } = [];
    }

    public enum ZoneType { Clue, Item, Lock, Exit }

    // Clickable rectangle on the room image. Coordinates are percents (0-100) of the image size.
    public class Zone
    {
        public int Id { get; set; }
        public int RoomId { get; set; }
        public Room Room { get; set; } = null!;
        [MaxLength(100)] public required string Name { get; set; }
        public ZoneType Type { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public string? Text { get; set; }
        [MaxLength(100)] public string? Answer { get; set; } // lock code, never sent to the browser

        public int? GivesItemId { get; set; }
        public Item? GivesItem { get; set; }
        public int? RequiresItemId { get; set; }
        public Item? RequiresItem { get; set; }
    }

    public class Item
    {
        public int Id { get; set; }
        public int QuestId { get; set; }
        public Quest Quest { get; set; } = null!;
        [MaxLength(100)] public required string Name { get; set; }
        [MaxLength(500)] public string? ImageUrl { get; set; }
    }

    public enum RunStatus { InProgress, Won, Lost }

    // One attempt of one player at one quest.
    public class Run
    {
        public int Id { get; set; }
        [MaxLength(450)] public required string UserId { get; set; }
        public IdentityUser User { get; set; } = null!;
        public int QuestId { get; set; }
        public Quest Quest { get; set; } = null!;
        public DateTime StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public RunStatus Status { get; set; }
        public int CurrentRoomOrder { get; set; } = 1;
        public int HintsUsed { get; set; }
        public int HintsUsedInRoom { get; set; }

        public List<RunItem> Inventory { get; set; } = [];
    }

    public class RunItem
    {
        public int RunId { get; set; }
        public Run Run { get; set; } = null!;
        public int ItemId { get; set; }
        public Item Item { get; set; } = null!;
    }
}
