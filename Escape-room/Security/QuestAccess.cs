using Escape_room.Models;

namespace Escape_room.Security
{
    public static class QuestAccess
    {
        // Everyone sees published quests that moderators haven't hidden; authors and admins also see the rest.
        public static bool CanSee(Quest quest, string userId, bool isAdmin) =>
            (quest.IsPublished && !quest.IsHidden) || quest.AuthorId == userId || isAdmin;
    }
}
