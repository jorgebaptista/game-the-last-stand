# The Last Stand

**[Play the original game in your browser](https://brainmotiongames.itch.io/the-last-stand)** · [2018 source](https://github.com/jorgebaptista/game-the-last-stand/tree/v1.0.0-beta.2) · [Credits](CREDITS.md)

While you aim your ballista at a giant, a pack of Draugr closes in from behind. In this tower defence game, a well-placed trap on one side buys you time to line up a shot on the other.

![The crimson Jottun King advances on the ballista in the final wave of Asgard](Distribution/Promotional/Asgard.png)

## How to play the Unity 6 edition

Defend Midgard, Jottunheim and Asgard through five waves each. The tower has to survive attacks from both directions.

The first time you enter Midgard, **How to Play** waits for you to choose **Play Midgard**. Open it again from **Extras** or press **Esc** during a level and choose **How to Play**.

| Action | Control |
| --- | --- |
| Aim | Move the mouse to either side of the tower |
| Shoot | Hold the left mouse button to charge, then release |
| Reload early | Press **R** |
| Check a purchase | Hover over a trap or repair icon to see its effect, price and how much more gold you need. |
| Build | Choose a trap by clicking or press **1** for palisade, **2** for spikes or **3** for tar. Click a highlighted spot. |
| Undo | Click **Undo** or press **Z** before the wave starts to refund the last trap or upgrade |
| Start the next wave | Press **Space** or click **Start** or **Skip** |
| Buy heavy bolts | In the last shop or during wave five, press **F** or click **Heavy bolts** below your ammo. |
| Pause | Press **Esc** |
| Skip credits | Press **Esc** or click **Skip** |

Open **Options** from the main menu or the pause screen to mute the game or adjust music and effects separately. The game remembers all three settings between sessions.

**Try this first.** Place spikes on one side of the tower. When you can afford tar, select it and look for the turquoise plus above your spikes. The preview shows the upgrade cost and effect. Combine the two to slow enemies as they take damage, then line up a shot while they bunch together. A fully charged bolt can pass through two kills and hit a third target. Each pass costs 20% of its remaining damage.

**Watch the edges.** Two gold arrows point in from the side of the next attack. Three red arrows warn of a giant. Look for the crimson Jottun King with gold horns in the last wave of Asgard.

**Save some gold for wave five.** In each world, 1,000 gold buys four heavy bolts that deal 50% more damage. The orange ammo icons show which shots are boosted. Reloading keeps your remaining heavy bolts. After the fourth shot you can buy another set.

**Earn three stars.** Clear a world for the first star. Finish with at least 50% tower health for another and hit with at least 65% of your shots for the third. A bolt counts once for accuracy even if it hits several enemies. The map keeps your best rating.

| Preview a trap upgrade | Choose a world |
| --- | --- |
| ![Combining spikes and tar in Jottunheim](Distribution/Promotional/TrapUpgrade.png) | ![Original campaign map on the world tree](Distribution/Promotional/Promotional_03.png) |

## About this edition

<details>
<summary>Original 2018 gameplay</summary>

| Trap placement | Defending the tower |
| --- | --- |
| ![Trap placement between waves](Distribution/Promotional/Promotional_01.png) | ![Firing the ballista from the central tower](Distribution/Promotional/Promotional_02.png) |

</details>

We made The Last Stand in 2018. The itch.io link above runs that original version. This Unity 6 edition keeps the three-world campaign and adds a shot guide that turns gold at full charge, time to try your first trap and fewer enemies in the last two waves. Survival and achievement tracking were unfinished prototypes.

The new edition previews each wave, refills your bolts between fights and pauses when the game loses focus. Short banners announce each wave and its end. On victory, the stars light up one by one above your results.

## Run the project

1. Install Unity Editor `6000.3.31f1` with Windows build support.
2. Add [Source/The Last Stand](Source/The%20Last%20Stand) in Unity Hub and let the first import finish.
3. Open `Assets/Scenes/Splash.unity` and enter Play Mode. Press a key at the title screen to start.
4. To build for Windows, open **File → Build Profiles** and select Windows x86-64. Keep the scene order as Splash, Menu, Level1, Level2 and Level3. Build to a new folder.

To package a clean build of the current commit with its controls, source link, credits and licence, run this from the repository root in PowerShell 7. Use a new ZIP filename and keep the output outside the build folder.

```powershell
./Tools/Package-WindowsRelease.ps1 -BuildFolder "C:\Builds\The Last Stand" -OutputZip "C:\Releases\The Last Stand.zip"
```

[Play Mode checks](Source/The%20Last%20Stand/Tests) cover audio settings across restarts, aiming, piercing, shop tooltips, repairs, trap upgrades and refunds, heavy bolts, spawn warnings, boss health and reach, wave transitions, animated stars, saved ratings, credits and focus loss. They use Unity Pipeline in a separate test copy.

## Team and licences

[Jorge Baptista](https://github.com/jorgebaptista) programmed the game. Julia Machado created the art. Miguel Salgueiro managed the project.

The code is licensed under the [GNU GPL v3](LICENSE). Assets are licensed under [CC BY-NC 4.0](https://creativecommons.org/licenses/by-nc/4.0/) except where listed in [the credits](CREDITS.md).
