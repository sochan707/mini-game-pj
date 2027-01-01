# Blob's Island

![Blob's Island](image/README/logo.png)

A 3D party game made in Unity for the Game Development course (CS-CADT, Year 3, Term 1). You play as Blob and compete against three bots in three minigames on a tropical island.

## Contents

- [About the project](#about-the-project)
- [Demo](#demo)
- [Screenshots](#screenshots)
- [Minigames](#minigames)
- [How a match works](#how-a-match-works)
- [Controls](#controls)
- [Requirements](#requirements)
- [Setup and play](#setup-and-play)
- [Playable build](#playable-build)
- [Team members and contributions](#team-members-and-contributions)
- [Assets and tutorial references](#assets-and-tutorial-references)
- [Midterm: Falling Tile](#midterm-falling-tile)

## About the project

| Item | Detail |
| --- | --- |
| Genre | Party game |
| Platform | Windows and macOS |
| Players | 1 player against 3 bots |
| Engine | Unity 6.3 LTS |
| Audience | Students and casual players |

Four blobs share the same moves: walk, jump, dive and push. You choose which minigames to play and how many rounds of each, and all blobs with the highest final score win the match. The bots follow fixed rules written in C#.

## Demo

[Watch the gameplay demo](https://drive.google.com/file/d/1L9YZWEyZ_kd91SSRmC3qIwWWvq0HapCU/view?usp=sharing)

## Screenshots

| Main menu | Lobby |
| --- | --- |
| ![Main menu](image/README/main-menu.png) | ![Lobby](image/README/lobby.png) |

| Falling Tile | Tsunami |
| --- | --- |
| ![Falling Tile](image/README/falling-tile.png) | ![Tsunami](image/README/tsunami.png) |

| Crown Rush | Results |
| --- | --- |
| ![Crown Rush](image/README/crown-rush.png) | ![Two blobs tied for first, followed by third and fourth](image/README/results.png) |

## Minigames

### Falling Tile

The arena is an 8 by 8 grid in four colors. A color is shown, a countdown runs, and every tile of another color drops. Some dropped tiles stay missing, leaving permanent gaps as the game progresses. The countdown starts at 5 seconds and gets shorter each round, down to 2 seconds. The last blob standing wins. After 120 seconds, everyone still standing shares first place.

### Tsunami

Cross the rocks from one island to the other while a giant wave follows you. You are out if you fall into the water, get hit by the wave or drop too far behind. The first blob over the finish line wins.

### Crown Rush

Wear the crown as long as you can. A push or a dive that knocks the wearer over drops the crown, and anyone can grab it. Picking it up makes you faster for 2 seconds. After 60 seconds, the longest total time wins.

## How a match works

In the Lobby, choose **Easy Bots** or **Hard Bots** and select up to 5 rounds of each minigame. Select at least one round to start the match.

Each round awards 100, 75, 50 and 25 points by place. The [standings](image/README/standings.png) show the running totals after each round. Blobs with equal totals share a rank and get separate podiums with the same height and badge. For example, two blobs tied for first leave third and fourth for the other two.

If you are eliminated in Falling Tile or Tsunami, you can spectate the remaining bots and use the speed button to switch between **1×** and **2×** speed until the round ends.

Between rounds, **Next** starts the next scheduled game. The match ends after the last scheduled round, even if everyone ties. **Play Again** restarts the same set of rounds with fresh scores. **Main Menu** immediately clears the match and returns to the menu from either results screen.

## Controls

| Key or button | Action |
| --- | --- |
| `W` `A` `S` `D` | Move |
| `Space` | Jump |
| `Left Ctrl` | Dive |
| `E` | Push |
| `[` `]` | Turn the camera (Falling Tile) |
| Pause / Resume buttons (mouse) | Pause and resume in all three minigames |
| Sound button (mouse) | Mute or unmute audio in all three minigames |
| Speed button (mouse, after elimination) | Switch between 1× and 2× speed while spectating (Falling Tile and Tsunami) |

## Requirements

| Item | Version |
| --- | --- |
| Unity | 6000.3.8f1 (Unity 6.3 LTS) |
| Render pipeline | Universal Render Pipeline (URP) 17.3.0 |
| Input | Input System 1.18.0 |
| UI | uGUI 2.0.0, TextMesh Pro |
| OS | Windows or macOS |

Open the project with Unity `6000.3.8f1`. Another version will upgrade the project files.

## Setup and play

### Play in the Unity Editor

1. Clone the repository:
   ```
   git clone https://github.com/sochan707/mini-game-pj.git
   ```
2. Open Unity Hub, click Add, then Add project from disk, and select the `mini-game-pj` folder.
3. Open the project with Unity `6000.3.8f1`. The first open takes a few minutes while Unity imports the assets.
4. Open `Assets/Scenes/MainMenuV2.unity`.
5. Press Play, then click Start.

### Make a build

1. In Unity, open File > Build Profiles.
2. Check that `MainMenuV2` is first in the scene list.
3. Pick Windows or macOS and click Build.

### Scenes

| Scene | Purpose |
| --- | --- |
| `MainMenuV2` | Start and Exit |
| `Lobby` | Choose minigames and rounds |
| `FallingTile` | Falling Tile |
| `Tsunami` | Tsunami |
| `Crownrush` | Crown Rush |
| `Results` | Standings and final rankings |

## Playable build

[Download the Windows and macOS builds from Google Drive](https://drive.google.com/drive/folders/136emL6rQIOe5XNv2kgxhUwwZtxWqMl5Y?usp=sharing)

The folder contains both versions. Download the build for your operating system:

- **Windows:** Download and extract the Windows build, then open the game's `.exe` file. Keep the extracted files and folders together.
- **macOS:** Download `mini-game-Mac.zip`, extract it, then open `mini-game-Mac.app`.

Unity is not required to play either version.

## Team members and contributions

| Member | Contributions to Blob's Island |
| --- | --- |
| Sarin Meas Sochan | Player systems and game flow, finding and fixing bugs, crown pickup and holding timer, drowning, camera movement, project setup, repository management and pull request merges. |
| Kaing Menglay | Menu and UI design, Tsunami scene and rocks, Crown Rush map. |
| Phea Sreynith | Lobby and game selection, Results screen, scoring and round management. |
| Chhon Chhaychanvibol | Player movement, bot development for all three minigames, and spectating. |

See [Midterm: Falling Tile](#midterm-falling-tile) for the team's earlier contributions.

## Assets and tutorial references

### Art and audio

| Asset | Use | Credit |
| --- | --- | --- |
| [Toon Tropical Lite: Free Stylized Island Starter](https://assetstore.unity.com/packages/3d/environments/landscapes/toon-tropical-lite-free-stylized-island-starter-421052) | Island environment assets | Halfwatt Games, Unity Asset Store |
| [Little Private Beach](https://poly.pizza/m/2AeF-fuFHNu) | Both islands in Tsunami use the scene’s ocean. The starting beach also has a reshaped shoreline and fewer props. | Carson Lam, Poly Pizza, [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) |
| [Pebble Round (variant 1)](https://poly.pizza/m/jecVTh3aQV) | Rocks in Tsunami | Quaternius, Poly Pizza, [CC0](https://creativecommons.org/publicdomain/zero/1.0/) |
| [Pebble Round (variant 2)](https://poly.pizza/m/nMf8LHOsbM) | Rocks in Tsunami | Quaternius, Poly Pizza, [CC0](https://creativecommons.org/publicdomain/zero/1.0/) |
| [Pebble Round (variant 3)](https://poly.pizza/m/icVsN3lmVy) | Rocks in Tsunami | Quaternius, Poly Pizza, [CC0](https://creativecommons.org/publicdomain/zero/1.0/) |
| [Wave](https://poly.pizza/m/6mpwUZqCgzy) | Tsunami wave | Poly by Google, Poly Pizza, [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) |
| [Sand castle](https://poly.pizza/m/5iuHHfVoaza) | Crown Rush beach | Poly by Google, Poly Pizza, [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) |
| [Stylized Coin Pack](https://assetstore.unity.com/packages/3d/props/stylized-coin-pack-15-coins-gold-silver-bronze-wood-340494) | 3D coin models | PolyKebap, Unity Asset Store |
| [Crown](https://poly.pizza/m/i0PZVuVlYv) | Crown Rush | Quaternius, Poly Pizza, [CC0](https://creativecommons.org/publicdomain/zero/1.0/) |
| [Orange Chaise Lounge Chair](https://poly.pizza/m/8ir-Gw1ZObm) | Crown Rush | S. Paul Michael, Poly Pizza, [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) |
| [Blue/White Beach Umbrella](https://poly.pizza/m/1BLLDjRdxoa) | Crown Rush | S. Paul Michael, Poly Pizza, [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) |
| [Red/White Beach Umbrella](https://poly.pizza/m/2li3sdSkmCI) | Crown Rush | S. Paul Michael, Poly Pizza, [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) |
| [`idoberg-tropical-house-melody-loop-v2-265392.mp3`](https://pixabay.com/es/sound-effects/musical-tropical-house-melody-loop-v2-265392/) | Background music | IdoBerg, Pixabay |
| `Coin.mp3`, `Win.mp3`, `lostSound.mp3` | Sound effects | Downloaded from [Pixabay](https://pixabay.com/); individual item links were not recorded |
| `sky backgroud.jpeg`, `sky2.jpg` | Background images | Downloaded from [Pixabay](https://pixabay.com/); individual item links were not recorded |
| `4161612.jpg` | Main menu background (midterm) | [Magnific (formerly Freepik)](https://www.magnific.com/free-photos-vectors/background-sky/4) |
| `winLost_bg.jpg` | End-game background (midterm) | [Codemtics_Inc, GraphicRiver](https://graphicriver.net/item/2d-parallax-backgrounds/25132837) |
| `blue-sky-and-cloud-abstract-nature-landscape-cartoon-background-decoration-vector.jpg` | Separate sky image | Original source not confirmed |
| Game icons, including `clock.png`, `Coins.png`, and `Pause.png` | UI icons | [Flaticon](https://www.flaticon.com/) |
| Blob player model | Player character | Made by the team |

### Unity packages

- [Universal Render Pipeline](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.3/manual/index.html)
- [Input System](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.18/manual/index.html)
- [TextMesh Pro](https://docs.unity3d.com/Packages/com.unity.ugui@2.0/manual/TextMeshPro/index.html)

### Tutorials

- none

### AI assistance

- **GPT-6.1 Sol:** Helped resolve merge conflicts and write commit messages.
- **GPT-6.3 Astra:** Generated some assets like the sand island in falling tile mini game.
- **GPT-6.3 Astra:** Helped review project scripts and scene settings for accurate gameplay documentation, verify asset credits, update the README.
- **Claude Sonnet 5.5:** Helped reduce the Blob model's polygon count to improve performance.
- **Claude Opus 5.5 and Sonnet 5.5, with sub-agents:** Helped create example document structures and proposal wording, including repetitive writing assistance. These were examples only.
- **Claude Sonnet 5.5, with a sub-agent and VS Code hooks:** Assisted with writing commit messages.
- **Claude Sonnet 5.6, with sub-agents:** Helped write summaries and generate PDFs to support understanding of the project.
- **Claude Opus 5.5, Sonnet 5.5, and Haiku 4.5, with sub-agents:** Helped locate relevant code and learning resources, including YouTube tutorials and web references.

## Midterm: Falling Tile

The midterm version was a single mini-game: collect the coins before the timer ran out without falling off the platforms.

![Midterm Falling Tile](image/README/1794833025677.png)

* [Watch the midterm gameplay demo (MP4)](https://drive.google.com/file/d/1H5G6QEVo2FXxZX5zylUwr4MrscoKr2Pt/view?usp=sharing)
* [Download the midterm macOS build (ZIP)](https://drive.google.com/file/d/1GMHj6ar7lzf5PAOOGyCE8iYNU3_9hmyl/view?usp=sharing)

### Midterm team credits

| Member | Role | Contributions |
| --- | --- | --- |
| Sarin Meas Sochan | UI and lead programming | Project setup, repository management, pull request reviews and merges, main menu and start page, moving walls and wall spawner, coin collection. |
| Kaing Menglay | UI, gameplay, assets and audio | Sample scene and prefabs, URP settings, gameplay HUD (timer, coins, pause), mission UI and map, audio, timer logic and 3D character modeling. |
| Phea Sreynith | UI and game design | Color materials, end game screen with win and lose panels, and audio. |
| Chhon Chhaychanvibol | Player movement and character design | Walking, jumping, dashing and facing, camera follow, color platform rounds, Blob 3D model and animation. |
