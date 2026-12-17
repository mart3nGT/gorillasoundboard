# Gorilla Tag Soundboard Panel

A BepInEx plugin for Gorilla Tag. Hold **B** on the right controller to open a floating soundboard panel; touch a button with your right hand to play a sound.

## Setup
1. Install BepInEx in Gorilla Tag.
2. Edit `<GT>` in `SoundboardPanel.csproj` to point at your Gorilla Tag install folder.
3. Build: `dotnet build -c Release`
4. Copy `SoundboardPanel.dll` into `BepInEx/plugins/`.
5. Put `.wav`, `.mp3` or `.ogg` files in `BepInEx/plugins/Soundboard/` and restart the game.

## Notes
- Sounds play locally only (other players won't hear them).
- Uses `Player.Instance.rightControllerTransform`; a game update may rename it.
- Modding Gorilla Tag can get you banned. Use it only where mods are allowed.
