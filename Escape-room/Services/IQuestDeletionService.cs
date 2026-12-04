namespace Escape_room.Services
{
    // Deletes a quest with all its rooms, zones, items, runs and pictures.
    public interface IQuestDeletionService
    {
        Task DeleteQuestAsync(int questId);
    }
}
