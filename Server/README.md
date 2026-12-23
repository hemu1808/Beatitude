# Beatitude race and save service

Use Node.js 22 or later. The service uses built-in modules. From the project root run the tests, then start a local session.

```powershell
node --test Server/server.test.mjs
node Server/server.mjs
```

The process binds to `127.0.0.1:8787`. Set `PORT` or `BEATITUDE_DATA` before launch to change the port or data folder. The default folder is `Server/data`, ignored by Git. A single Node process owns this folder. Writes use a temporary file followed by a rename.

## In the game

Open **Challenges → Weekly race & online**. A UTC Monday starts a new maze for everyone. Play works offline. For local tests on the same computer, leave the loopback address in place. A phone needs a trusted HTTPS address pointing to its server. The client accepts an HTTPS origin without a path, or a numerical loopback address for local development.

1. **Weekly top** reads the tournament standings. **Maze top** reads the board selected in Challenges. Choose a row to race the recorded ghost. Enable **Show best run** and turn off **Reduce motion** to see the ring.
2. **Create key** generates a random 256-bit secret. Copy it to a private location. The game remembers the address and keeps the key in memory for the session. Changing the address clears the key. The same key gives access to the same cloud slot on another device. There is no reset service.
3. Finish in three minutes or less without using Hint. Return to this panel before starting another run. **Post to maze leaderboard** shares the most recent run and **Enter weekly standings** posts a run on the active weekly board. Each list retains one best per key and at most 50 players. Public rows show a per-board pseudonym, time, move count and ghost.
4. To transfer progress, **Compare saves**, choose **Back up this device**, then **Write cloud save**. On the second device paste the same key on the same server. Compare again and confirm **Restore from cloud**. Restoring replaces the local journey and reloads Main. Input settings, daily streaks, local statistics and the device leaderboard stay local. A revision mismatch requires a fresh comparison.

## Verified weekly races

Build the verifier from this same checkout with the .NET 8 SDK. The Node process needs the .NET 8 runtime on its path. Launch from the repository root.

```powershell
dotnet build Server/Verifier -c Release
$env:BEATITUDE_VERIFIER = (Resolve-Path Server/Verifier/bin/Release/net8.0/Verifier.dll).Path
node Server/server.mjs
```

Choose **Verify weekly run** after a hint-free weekly finish. This action sends the latest in-memory steering trace. **Verified weekly top** lists only server-replayed runs. The ordinary weekly and per-maze lists stay separate. Each list orders by time, then fewer moves, keeping the first entry on an exact tie.

GET and POST use `/v1/verified/{B1-code}`. POST requires the private key, the current UTC week, and JSON containing `rules` set to 1 and `inputs` containing base64 data. Each 50 Hz tick stores two little-endian floats for world-space steering after camera rotation. The trace must end on the first finish tick, within 9,000 ticks. The service derives time, moves and ghost from the shared B1 generator, collision body and mechanisms. Only those results and the board-specific public identity appear in standings. The service discards the inputs. It limits each verification to five seconds and runs at most two concurrently. Missing configuration disables this category. Keep the verifier and server revision together and change the rules version and standings namespace before incompatible physics changes.

Run `Tools/test-managed.ps1 -FullSweep` with Node installed in an imported Windows checkout. It records five weekly client runs and compares each public ghost, move count and time with the server result. Recheck these on IL2CPP devices. Replay verifies legal steering under server rules. It cannot establish who generated the steering, whether hints were viewed elsewhere or whether the player used automation.

## Operational limits

The ordinary weekly and maze boards accept player-reported times. Their checks cover the layout checksum, active week, sample count, bounds, start and finish. Treat those boards as casual play.

The operator can read uploaded progress and public replays. A bearer key grants access, and losing it loses access. Keep it away from untrusted servers. No hosted service is included. Before public operation, put a TLS reverse proxy in front of the loopback listener, restrict logs, add rate and storage limits, set retention and deletion rules, and arrange backups. Use shared transactional storage before running multiple service processes. A public launch also needs a privacy review and abuse handling.

## Endpoints

| Method and path | Purpose |
|---|---|
| GET /v1/boards/{code} | Get the fastest runs for one B1 board |
| GET /v1/weekly/{code} | Get one weekly tournament's standings |
| POST either leaderboard path | Submit seconds, moves and a base64 ghost with a bearer key |
| GET /v1/save | Read the key's revision and snapshot. Revision zero means empty |
| PUT /v1/save | Write a v2 snapshot with the expected revision. A conflicting write returns HTTP 409 |

Requests with a body use JSON. The limit is 8 KiB per casual run, 97,000 bytes per verified run and 512 KiB per cloud write. The server stores a hash of the bearer key and returns separate public pseudonyms.
