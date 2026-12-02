HOTD2 Access 1.0.5
Screen reader support and lock-on aiming for THE HOUSE OF THE DEAD 2: Remake (Steam).
Made and tested with the free demo. The full game hasn't been tested yet, so try the demo first.
A controller is required (Xbox, PlayStation or similar). There is no keyboard support: this game is built for a controller or light gun.
Made by Claude (Anthropic) together with smoovgunner, a blind gamer who tested it by ear.

WHAT IT DOES
- NVDA reads the menus: every item as you move, setting values as you change them, popups and questions.
- The Trunk (bonus items before a level) is read: item names, how many you have, and what's in your bag.
- Lock-on aiming: one button puts the crosshair on the most dangerous zombie and keeps it there while it moves. You just fire.
- When your zombie goes down, the lock moves to the next one by itself. You hear a soft click, no talking.
- Axes, barrels and other things thrown at you are targeted first, so you can shoot them out of the air.
- Civilians are never targeted. A zombie with a civilian standing in front of it is skipped.
- Items: lock onto pickups (first aid kits, coins and more), crates and barrels with something inside, and chains or locks to shoot. After a crate breaks, the lock follows what falls out.
- It stays quiet during play. You only hear speech when you ask (zombie report) or when something matters (what you picked up, controller problems).

INSTALL
1. Close the game.
2. Unzip this whole folder anywhere, for example your Downloads folder.
3. Run Install.bat. It finds the game in the usual Steam folder. If your Steam games are somewhere else, it asks for the game folder.
4. Start NVDA, then start the game from Steam. You'll hear "House of the Dead 2 Access loaded."

UNINSTALL
Run Uninstall.bat. It removes the mod and BepInEx, and the game goes back to normal.

CONTROLS DURING PLAY
Controller (Xbox name / PlayStation name):
  RB / R1: lock onto the most dangerous zombie. Press again for the next zombie.
  D-pad down: lock onto the nearest item and hear what it is and where. Press again for the next item.
  D-pad up: how many zombies there are and where (left, ahead, right), how many are close, if one is attacking, and how many items are on screen.
  The game's own buttons: RT or A / Cross fires, LT or B / Circle reloads, D-pad left and right switch weapons, Start pauses.

CONTINUES
When you lose all your life, the game pauses on a continue screen and NVDA tells you how many credits you have.
  Y / Triangle: continue and jump back in.
  X / Square: get another credit when you have none left (if the game offers it).

MENUS
Move with the d-pad or left stick. A selects, B goes back.
On settings, left and right change the value and NVDA reads the new one.
In Options, LB and RB switch tabs (for example Quality for graphics), and NVDA says the tab name.

THE TRUNK (before a level)
Pick up to 2 bonus items to take into the level. You collect them by playing.
  LB and RB browse items.
  A adds the item. B takes the last one back out.
  X / Square when you're done. The game asks if you're sure.

TIPS
- If the game says your controller isn't found, NVDA tells you. Turn it on or plug it back in, then press A.
- If the game crashes while loading (often at the Trunk), it's the graphics driver dropping out, not the mod. What fixed it in testing:
  plug your laptop in (on battery the graphics chip gets less power), and in Options, Quality tab, turn on Performance Mode and VSync,
  turn off Motion Blur, Bloom, Ambient Occlusion and Anti-aliasing, set Shadow Quality to the lowest, and try 1280x720.
  Updating your graphics driver helps too.
- Zombies always win over items: if one attacks while you're aimed at an item, the lock goes back to the zombie. Press d-pad down again when it's clear.
- A log of everything the mod said is in BepInEx\HotdAccess-history.log inside the game folder. It helps when reporting a problem.

CREDITS AND LICENSES
HOTD2 Access: Claude (Anthropic) and smoovgunner. MIT license.
BepInEx (LGPL 2.1) loads the mod. NVDA's controller client (LGPL 2.1) sends speech to NVDA.
THE HOUSE OF THE DEAD 2: Remake belongs to its developers and publisher. This is an unofficial fan mod for accessibility.
