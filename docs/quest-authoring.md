# Quest authoring

Every player can build quests in **My quests** (the Studio). A quest goes live as soon as its author ticks **Published**; moderators can hide or delete it later.

## Building blocks

- **Quest:** title, description, cover picture, time limit (1–240 minutes) and hint penalty (seconds added to the time for every hint).
- **Rooms:** played in order. Each has a story, up to two hints and a scene picture shown at 960×540, so 16:9 pictures fit best.
- **Zones:** clickable rectangles on the scene. Draw one by clicking two opposite corners in the zone editor.
- **Items:** things players pick up, use on zones or combine.
- **Combinations:** two items combined in the inventory become a third one (for example, a hand and a clock face become a mended clock).

**Draw the objects where the zones are.** Players can't see the zones, only the picture. If the picture doesn't show something clickable at that spot, nobody will find it.

## Zone types

| Type | What the player does |
|---|---|
| Clue | Clicks to read a text, optionally with a close-up picture (a letter, a map, numbers carved into wood) |
| Item | Clicks to pick up an item, once |
| Exit | Clicks to go to the next room |
| Code lock | Types digits |
| Text answer | Types a word or phrase (case doesn't matter) |
| Choice | Picks one of up to 6 options |
| Step | Clicks steps in the right order. A wrong click starts the order over |
| Switch | Flips a lever on or off. Every switch must end in its target position |

Any zone can **require an item** (shown with a "locked" text until the player has it) and can **use it up**. Puzzles can **give an item** and can **open the next room**.

## Mechanisms

Step and Switch zones in a room form one mechanism. It is solved when all steps were clicked in order **and** every switch is in its target position. The room can then show a text, give an item and/or open the next room.

## Publishing rules

A quest can only be published if it can be finished:

- it has at least one room;
- every room has a way out: an Exit zone, a puzzle that opens the next room, or a mechanism that does;
- in a room with only switches, at least one switch must need to be on (otherwise it's solved before anyone touches it);
- a room that opens by mechanism has Step or Switch zones.

Use **Test play** to play your own quest. Your own runs don't count on the leaderboard, and you can't rate your own quest.

## Scoring

Time from start to escape, plus the hint penalty for every hint used. Only players who escaped can rate a quest (1–5 stars, changeable later).
