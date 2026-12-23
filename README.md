# Rotterdam Quest

"Rotterdam Quest" is an augmented reality mobile game that takes players on an interactive tour of the city of Rotterdam. The game combines elements of exploration, puzzle-solving, and storytelling to create an engaging and educational experience.

## Gameplay

Players use their mobile devices to explore the city and interact with virtual objects and characters. The game features a map that guides players to different locations, where they can complete challenges and learn about the city's history and culture.

## Features

*   **Augmented Reality:** The game uses AR technology to overlay virtual objects and characters onto the real world.
*   **Interactive Storytelling:** The game features a branching narrative that allows players to make choices that affect the outcome of the story.
*   **Educational Content:** The game includes information about Rotterdam's history, architecture, and cultural heritage.
*   **Photo Mode:** Players can take photos of themselves with virtual characters and objects.

## Technical Details

The game is built using the Unity game engine and makes use of the following technologies:

*   **AR Foundation:** For handling augmented reality features.
*   **LeanTween:** For creating animations and visual effects.
*   **Native Gallery:** For saving photos to the device's gallery.

### Key Scripts

*   **SequenceManager.cs**: The steps of the main quest. Remembers the current step, so the player can continue later.
*   **PlayerLocation.cs**: Owns the GPS: permission, starting, recovering when the location is switched on later.
*   **DevicePermissions.cs** / **GameDialog.cs**: Ask for the location and the camera, and explain what to do after a refusal.
*   **GeoMap.cs**: Turns GPS coordinates into positions on the drawn map. New cities are added here.
*   **DynamicMapController.cs**: The map: follows the player and zooms.
*   **MapMarkerManager.cs** / **MapMarker.cs**: The places unlocked by side quests.
*   **SideQuestQuestion.cs**: Side quests and their rewards.
*   **PhoneCamera.cs** / **CameraPanelManager.cs**: Live camera, filters and photos.
*   **ARPrefabPlacer.cs**, **EnemyInteraction.cs**, **BattleManager.cs**: The AR battle.
*   **GameProgress.cs**: Saved progress, items and map markers.

### Testing without a phone

*   Play `IN_GAME_SCENE`: the Editor pretends you are at the starting point. Walk with the arrow keys and zoom with the mouse wheel.
*   Automatic tests: Window > General > Test Runner > EditMode.

## Getting Started

To get a local copy up and running follow these steps.

### Prerequisites

*   Unity Hub
*   Unity 2022.3.x or later

### Installation

1.  Clone the repo.
2.  Open the project in Unity Hub.
3.  Unity will download and install the necessary packages.
4.  **Set the aspect ratio to 1080:2400 in your build settings!!!** 
5.  Build for your target device (Android).

**NOTE: If you don't set the correct aspect ratio, the UI elements will appear stretched.**

