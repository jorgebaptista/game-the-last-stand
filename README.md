# The Last Stand

**[Play in your browser](https://brainmotiongames.itch.io/the-last-stand)** · [Source for the original 2018 release](https://github.com/jorgebaptista/game-the-last-stand/tree/v1.0.0-beta.2) · [Credits](CREDITS.md)

One ballista, two fronts. As a giant approaches from the left, a pack of Draugr rushes in from the right. Lay spikes and tar to hold one side, then swing the ballista around and line up a shot through the crowd.

![The crimson Jottun King advances on the ballista in the final wave of Asgard](Distribution/Promotional/Asgard.png)

## How to play

Defend **Midgard, Jottunheim and Asgard** through five waves each. The first time you enter Midgard, choose **Play Midgard** to close the guide and start. You can reopen it from **Extras** or the pause menu.

| Action | Controls |
| --- | --- |
| Aim and fire | Move the mouse to either side. **Hold the left mouse button** until the dots turn gold, then release. |
| Reload early | **R** |
| Build | Press **1** for a palisade, **2** for spikes or **3** for tar, then click a highlighted spot. Hover over the shop icons for prices and effects. |
| Undo a purchase | **Z** refunds your last trap or upgrade before the wave starts. |
| Start the next wave | **Space** starts the wave or skips the countdown. |
| Buy heavy bolts | **F** buys four shots for 1,000 gold from the final shop onward. |
| Pause or skip credits | **Esc** |

| Combine spikes and tar in Jottunheim | Choose a world on Yggdrasil |
| --- | --- |
| ![A turquoise plus marks a trap that can be upgraded](Distribution/Promotional/TrapUpgrade.png) | ![The campaign map on the world tree](Distribution/Promotional/Promotional_03.png) |

<details>
<summary>Trap combinations, charged shots and three-star goals</summary>

- **Stack traps.** Place spikes, then select tar and look for the turquoise plus over the spikes. The combined trap slows enemies while they take damage.
- **Line up a shot.** A fully charged bolt can pass through two kills and hit a third target. Each pass costs 20% of its remaining damage.
- **Watch the edges.** Two gold arrows show the next attack direction. Three red arrows warn of a giant.
- **Spend your gold.** Heavy bolts deal 50% more damage. The orange ammo icons show how many remain. Reloading keeps them, and you can buy another set after the fourth shot.
- **Earn three stars.** Clear the world, keep at least 50% tower health and hit with at least 65% of your shots. A piercing shot counts once for accuracy. The map keeps your best rating.

</details>

## About the game

We made The Last Stand in 2018. The Unity 6 edition keeps the original art and three-world campaign. It gives you time to try your first trap, previews incoming waves and eases the final difficulty spike. You can undo purchases between waves, buy heavy bolts for the finale and replay a world to improve your star rating.

<details>
<summary>See the original 2018 game</summary>

| Trap placement | Defending the tower |
| --- | --- |
| ![Trap placement between waves](Distribution/Promotional/Promotional_01.png) | ![Firing the ballista from the central tower](Distribution/Promotional/Promotional_02.png) |

</details>

<details>
<summary>Run, build and test the Unity project</summary>

1. Install Unity Editor `6000.3.31f1` with Windows or Web build support.
2. Add [Source/The Last Stand](Source/The%20Last%20Stand) in Unity Hub and let the first import finish.
3. Open `Assets/Scenes/Splash.unity` and enter Play Mode. Click or press a key at the title screen.
4. In **File → Build Profiles**, choose Windows x86-64 or Web. Keep the scene order as Splash, Menu, Level1, Level2 and Level3.

**Web** — Build to a new folder named `LastStand` with compression disabled, data caching off and the Minimal template. Use a 1280 × 720 canvas. To reproduce the itch.io loading screen, replace the generated `index.html` with [the release page](Tools/Web/index.html) and copy [Logo.png](Distribution/Promotional/Logo.png) alongside it as `sign.png`. Include [CREDITS.md](CREDITS.md) and [LICENSE](LICENSE). If you change the game, update the source link in the page to your revision. Serve the folder over HTTP to test it. Zip the contents with `index.html` at the archive root.

**Windows** — Build to a new folder. To package a clean build of the current commit with its controls, source link, credits and licence, run this from the repository root in PowerShell 7. Use a new ZIP filename and keep the output outside the build folder.

```powershell
./Tools/Package-WindowsRelease.ps1 -BuildFolder "C:\Builds\The Last Stand" -OutputZip "C:\Releases\The Last Stand.zip"
```

[Play Mode checks](Source/The%20Last%20Stand/Tests) cover audio settings across restarts, aiming, piercing, shop tooltips, repairs, trap upgrades and refunds, heavy bolts, spawn warnings, boss health and reach, wave transitions, animated stars, saved ratings, credits and focus loss. They use Unity Pipeline in a separate test copy.

</details>

## Team and licences

[Jorge Baptista](https://github.com/jorgebaptista) programmed the game. Julia Machado created the art. Miguel Salgueiro managed the project.

The code is licensed under the [GNU GPL v3](LICENSE). Assets are licensed under [CC BY-NC 4.0](https://creativecommons.org/licenses/by-nc/4.0/) except where listed in [the credits](CREDITS.md).
