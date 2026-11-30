# TikTok Games

A Unity project containing interactive games controlled by TikTok LIVE chat. Viewers can submit guesses or moves through stream chat while the host runs the game locally.

## Games

The project currently includes these playable scenes:

- **Asudokui** (`Assets/Scenes/Asudokui.unity`) — A generated 9×9 Sudoku puzzle. Viewers submit numbers through TikTok chat, and the game tracks progress and top players.
- **Chess** (`Assets/Scenes/Chess.unity`) — A viewer-participation chess game with a Stockfish opponent, move highlighting, evaluation display, and a leaderboard.
- **Katale** (`Assets/Scenes/Katale.unity`) — A Malay Wordle-style word game. Viewers guess five-letter Malay words through chat.
- **Nagara** (`Assets/Scenes/Nagara.unity`) — A timed city/country guessing game. Viewers submit countries matching the randomly selected starting letter.

## Requirements

- Unity **2022.3.62f3**
- A platform supported by the installed Unity packages
- A TikTok account and an available TikTok LIVE stream for live chat testing
- Git with Git LFS if large binary assets are added to the project
- A Stockfish executable for the Chess scene

Open the Unity project in Unity Hub or Unity Editor rather than using the generated Visual Studio solution as the project entry point.

## Getting started

1. Clone the repository:

   ```bash
   git clone https://github.com/kuihsan/Asudokui.git
   cd Asudokui
   ```

2. Open the project in Unity Hub.
3. Select Unity **2022.3.62f3** when prompted.
4. Allow Unity to restore packages and import assets.
5. Open one of the game scenes under `Assets/Scenes`.
6. Press **Play** in the Unity Editor.
7. In the scene's TikTok connection panel, enter either the TikTok host ID or room ID and select **Connect**.
8. Send chat messages from the TikTok LIVE stream to interact with the active game.

The scenes also expose input fields for local testing without TikTok chat.

## TikTok LIVE integration

The project uses [TikTokLiveUnity](https://github.com/frankvHoof93/TikTokLiveSharp/tree/TikTokLiveUnity). `GenericTikTokReceiver` subscribes to TikTok connection and chat events, displays chat messages, loads viewer profile images, and forwards messages to the active game through the `IChatReceiver` interface.

Game-specific receivers implement the same interface:

- `SudokuManager`
- `WordleManager`
- `NagaraManager`
- `ChessGameManager`

A scene must have the following configured before chat input can be processed:

- A `TikTokLiveManager` instance
- Host ID or room ID input fields
- A Connect button
- A chat scroll view and row prefab
- A receiver target implementing `IChatReceiver`
- Correct references assigned in the Unity Inspector

Do not commit TikTok credentials or private stream configuration to the repository.

## Chess setup

The Chess scene starts a Stockfish process for bot moves and evaluation. The executable is expected at:

```text
Assets/StreamingAssets/stockfish.exe
```

The executable is intentionally ignored by Git. Supply a compatible Stockfish build locally, then verify the `stockfishPath` field on `ChessGameManager` if the location differs.

## Project structure

```text
Assets/
├── Scenes/                         Main game scenes
├── Scripts/
│   ├── Asudokui/                  Sudoku gameplay and TikTok receiver
│   ├── Chess/                    Chess rules, bot integration, and scoring
│   ├── Katale/                   Malay Wordle gameplay
│   ├── Nagara/                   Country guessing gameplay and data loading
│   └── GenericTikTokReceiver.cs  Shared TikTok chat adapter
├── Resources/                    Runtime-loaded dictionaries and assets
└── Samples/                      TikTokLiveUnity sample content
Packages/                          Unity package manifest
ProjectSettings/                   Unity project configuration
```

## Data files

- Nagara loads the country list from `Resources/country-text`.
- Katale loads Malay word definitions from its dictionary asset/script data.
- Viewer profile images are cached by `ProfileImageCache` during runtime.

If a required dictionary or resource is moved, update the corresponding resource path and scene references.

## Development notes

- Keep game logic on Unity's main thread when updating UI or scene objects.
- Assign serialized fields and prefab references in the Inspector after opening a scene.
- When adding a new chat-driven game, implement `IChatReceiver` and connect it to `GenericTikTokReceiver` in the scene.
- Add new scenes to the build settings before creating a standalone build.
- `Library`, `Temp`, build output, generated IDE files, and the Stockfish executable are excluded by `.gitignore`.

## License and third-party assets

This repository includes third-party Unity packages and sample content. Review the license terms of each dependency before redistributing a build, especially TikTokLiveUnity, Stockfish, DOTween, Mask Transitions, and imported art or audio assets.
