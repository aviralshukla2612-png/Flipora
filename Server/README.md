# FLIPORA Online Multiplayer Server

Zero-dependency RFC-6455 WebSocket + HTTP server for real-player matchmaking, live private rooms (`FLP-XXXX`), synchronized turns/cards/UNO, and real user-to-user live chat.

## Start Server Locally

```bash
cd Server
node flipora_server.js
```
(Or double-click `Server\start_server.bat` on Windows.)

- Default WebSocket URL: `ws://127.0.0.1:8765`
- Health check endpoint: `http://127.0.0.1:8765/health`

## Connect Across Two Devices (Wi-Fi / LAN / Mobile)

1. Run `node flipora_server.js` on your PC (binds `0.0.0.0:8765`).
2. Allow TCP port `8765` through Windows Firewall if prompted.
3. Find your PC's local IP (`ipconfig` -> e.g. `192.168.1.42`).
4. On the second phone/PC build, open **Settings -> ONLINE SERVER URL** in FLIPORA and enter `ws://192.168.1.42:8765`, then tap **CONNECT**.
5. To deploy publicly on any Node host (Render / Railway / VPS), run `node flipora_server.js` with `PORT` env var and set `wss://your-domain.com` in Settings.

## Enable Gemini AI Bot Chat (Recommended for Production / AWS)

Set `GEMINI_API_KEY` as an environment variable on your server so AI opponents talk naturally using **Gemini (`gemini-3.5-flash-lite`)** via the server without exposing your API key inside Android/iOS client builds:

```bash
set GEMINI_API_KEY=your_gemini_api_key_here
node flipora_server.js
```

If `GEMINI_API_KEY` is omitted, the server automatically uses its natural Indian persona banter fallback.

## Run Automated End-to-End Test

```bash
node Server/test_multiplayer_e2e.js
```
