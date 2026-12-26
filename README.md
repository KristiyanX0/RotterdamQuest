# Rotterdam Quest

![Rotterdam Quest](Store/feature-1024x500.png)

A walk through the centre of Rotterdam as a pixel-art adventure for Android. The Forsaken Scholar has cursed the landmarks of the city. You follow a drawn map from statue to tavern, collect what you need, and fight him in augmented reality.

<p>
  <img src="Store/screenshots/1.png" width="19%" alt="Start screen">
  <img src="Store/screenshots/3.png" width="19%" alt="The map with the first instruction">
  <img src="Store/screenshots/4.png" width="19%" alt="A main quest">
  <img src="Store/screenshots/6.png" width="19%" alt="A place unveiled by a side quest">
  <img src="Store/screenshots/8.png" width="19%" alt="The final battle: a special move and the moment for a photo">
</p>

## The game

* **A real route.** It starts at the Santa statue on Eendrachtsplein. The map follows the GPS, the pages turn when you arrive, and the walked part of the way fills with colour.
* **Main quests.** The Trash Goblin, the Forbidden Alley of Taverns and the Iron Dragon. Each ends with a photo with its own effect and gives you something for the battle: a potion, a shield and a sword.
* **Side quests.** Small challenges to do with friends. Each one unveils a real café, bar or shop as a diamond on the map. You can leave them at any moment.
* **The final battle.** Raise the shield when the Scholar attacks. Pick a special move and take his photo during the magic to daze him, then strike. Every move rests afterwards. When he wakes up he is furious, and only the shield helps. He gets faster with every heart he loses.
* **Made for a walk.** Progress is saved, the screen stays on, and the game can also be played without access to the location or the camera.
* **Private.** No advertisements, purchases or accounts. The location and the photos stay on the phone. See the [privacy policy](Store/privacy-policy.md).

The game is in English. The route "Bridge of the Howling Winds" is complete. The other two routes in the menu are locked, because they have no content yet.

## Run it

You need [Unity Hub](https://unity.com/download) and **Unity 6.7 LTS (6000.7.1f1)** with Android Build Support.

```
git clone https://github.com/KristiyanX0/RotterdamQuest.git
```

The download is large, because the three drawn maps are about 75 MB each. Add the folder in Unity Hub and open it. The first start takes a while, since Unity downloads the packages and imports the art.

### Play in the Editor

Open `Assets/Scenes/StartScreen.unity` and press Play. No phone or GPS is needed: on the map you stand at the starting point, walk with the arrow keys and zoom with the mouse wheel.

### Build for Android

From the menu **Tools > Rotterdam Quest**. The results are in `Builds/`.

| Menu | What it makes | Use it for |
| --- | --- | --- |
| Build Quick APK | 32-bit development build, without AR | A quick look on a phone |
| Build Test APK | 64-bit development build | Testing everything, AR included |
| Build Google Play Bundle | 64-bit `.aab` | Google Play |

The game needs Android 8.0 or newer. A bundle for the store must be signed with your own key, which does not belong in this repository.

## Test it

* **Automatic tests:** Window > General > Test Runner > EditMode.
* **Robots,** in Tools > Rotterdam Quest. They save pictures in `Builds/AutoPlay`:
  * *Play the Game Automatically* plays from start to end.
  * *Play Only the Battle Automatically* starts at the final battle.
  * *Look at All Screen Sizes* opens the pages on five kinds of screens.
  * *Play Without Following the Way* presses random things, turns back and leaves quests halfway.

## Find your way in the code

| Folder in `Assets` | What is in it |
| --- | --- |
| `Scenes` | In the order of the game: `StartScreen`, `Intro`, `Adventure` (the map and the quests), `BeforeBattle`, `Tutorial`, `Battle`, `Epilogue` |
| `Scripts` | The code, see below |
| `Art`, `Audio`, `Fonts` | Drawings and animations by part of the game, sounds and music |
| `Prefabs`, `Data` | Parts of the scenes, and the settings: health, inventory, hints, places of the diamonds |
| `Editor`, `Tests` | Builds and robots, automatic tests |

Templates and drawings that are only needed to make new pages are in `Design`, outside the game.

| Part | Start with |
| --- | --- |
| Steps of the quest and saving | `SequenceManager`, `GameProgress`, `QuestRoute` (the coordinates), `QuestNavigator` |
| Map and location | `DynamicMapController`, `GeoMap`, `PlayerLocation`, `RouteFill` |
| Side quests and diamonds | `SideQuestQuestion`, `MapMarkerSpawner`, `MarkerImage` |
| Camera and photos | `PhoneCamera`, `CameraPanelManager`, `SwordFromStone` |
| Battle | `Scholar`, `SpecialMoves` (photo and cooldown), `BattleManager` (sword, shield, potion), `ScholarPlacement` and `BattleGround` (where he stands) |
| Pages, dialogs, back gesture | `SceneFade`, `PageFade`, `GameDialog`, `BackButton`, `ScreenFit` |

Good to know before changing something:

* The pages are drawn for 1080 x 2400, and `ScreenFit` makes them fit on other screens. A new drawing of a whole page must have this size and reach all four edges, otherwise a thin line of what lies under it shows. `SceneTests` checks this, and that everything on the screens is in line.
* Open scenes with `SceneFade.Load`, and keep the screen on with `ScreenAwake.Keep`. Changing `Screen.sleepTimeout` while the game closes crashes it on Android.
* The battle does not wait for AR to find a surface. `ArBattleTests` checks this in the room that Unity simulates, without a phone.
* A new city needs its map and its corners in `GeoMap`.

The game uses AR Foundation with ARCore, LeanTween, Native Gallery and MOST Haptic Feedback.

## Google Play

The texts, pictures and answers for the store are in [`Store/`](Store). What is still missing before the release is in [`Store/OSTAVA.md`](Store/OSTAVA.md) (in Bulgarian).

## Credits

A game by **Mila Paparizova** and **Kristiyan Semerdzhiev**.

* Producing, creative direction, design, art and animation: Mila Paparizova
* Programming: Kristiyan Semerdzhiev
* Co-producing: Venetia Theodosiou
* Marketing consulting: Aleksandra Garcheva
* Music and sound effects: Pixabay

The testers and everybody else who helped are in the credits of the game.
