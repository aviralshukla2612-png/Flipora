# Flipora

16:9 landscape Unity card game project with Android/mobile UI, single-player AI opponents, local/WebSocket multiplayer server (`Server/`), and backend game-engine rules (`backend/`).

## Repository Structure
- `Assets/` — Unity scenes (`00_Boot`, `01_Auth`, `02_MainMenu`, `03_Gameplay`), C# scripts, UI sprites, and audio
- `ProjectSettings/` & `Packages/` — Unity project configuration and package dependencies
- `Server/` — Zero-dependency Node.js RFC-6455 WebSocket multiplayer & chat server
- `backend/` — NestJS / TypeScript game engine rules and unit tests
- `Keystore/` *(gitignored)* — Local Android release signing keystore (keep backed up safely outside git)
