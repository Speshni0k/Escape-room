namespace Escape_room.Models
{
    public enum ZoneType
    {
        Clue,        // shows text
        Item,        // puts an item into the inventory once
        Exit,        // opens the next room
        CodeLock,    // digits answer
        TextAnswer,  // word or phrase answer, case-insensitive
        Choice,      // pick one of several options
        Step,        // part of a click-in-the-right-order mechanism
        Switch,      // lever that must end up in its target position
    }
}
