# Record gameplay scenarios

Run from the checkout root on a Windows desktop with the [game test prerequisites](Integration.md#run-the-three-machine-regressions). Install FFmpeg and ffprobe on PATH with libx264, libwebp, drawtext and SSIM. The belt labels use the Windows Segoe UI Bold font. Allow about 12 GB free for the private runtime, build and uncompressed size estimate for five image sequences. The launcher checks free space before staging.

```powershell
dotnet run --project Tests/Runner -c Release -- --video
dotnet run --project Tests/Runner -c Release -- --video --shot overview --shot transfer
dotnet run --project Tests/Runner -c Release -- --video --shot belts
```

Use `--game`, `--harmony`, `--package` and `--dll-sha256` as in [choosing a build](Integration.md#choose-a-build). The default builds this checkout. The runner stages a disposable game, starts a fresh profile per process and checks the loaded DLLs, process, active packages and logs. Keep the desktop available during graphical runs. The game writes screenshots directly into its private profile. No existing colony, desktop recording, system audio or upload is involved.

## Select a shot

[Scenes.json](../../../Tests/Projects/Integration/Scenes.json) defines the camera offset in cells, vertical half-size in cells, rate, lead and tail in frames, hard frame limit, focus event, cover event and the object definitions in scope. The five IDs refer to specific test fixtures. To change the action, update the corresponding test and its assertions. The file contains no executable commands.

| Shot | What happens | Stop and cover |
|---|---|---|
| overview | S02a, four colonists on two inbound and two outbound jobs with a working DSU grid | Stop after all four deliveries. Cover at the two arm deliveries. |
| transfer | Same steps, close-up of the I/O port and both arms | End the shot after the arm deliveries. Continue testing the other deliveries off camera. |
| belts | Three 35-cell lanes with tracked inputs and outputs. Run 78 normal, 78 fast, 90 superfast, 36 paused and 60 resumed frames. | Cover at the first fast frame. Burn in the observed speed labels. |
| terminal | Start a real research job. Require both progress on the project and an active display. | Cover at the first progress event. Keep recording for 112 more frames. |
| drone | Give a field station an allowed area containing a designated oak. Observe flight, cutting, return job and docking. | Cover on return. Stop after docking. |

S02a starts a headless control once per batch. The same [delivery sequence](../../../Tests/Scenarios/Logistics/LogisticsTransfers.cs) runs on real ticks in both modes. The runner requires matching milestones and independent checks of all quantities, claims and queues. The workers can take different amounts of time. The other scenes use controlled power. The belt source and sink are test boundaries. The probe records item IDs, type and stack size. The research job is assigned by the test. The field station finds the cutting job.

The probe seeds quick-test setup and scene construction with 172031, requests a 101 × 101 map, sets the clock, requests clear weather and hides the HUD. It waits for the camera to settle at 1440 × 810 and UI scale 1. The stock renderer and simulation advance naturally. The sample target is 30 frames per second. Each recorded frame has a distinct render number and an observed tick interval since the previous sample. This preserves actual timing differences between runs.

## Read and repeat

Each invocation writes a new `artifacts/machine-tests/<run-id>/`. Start with `summary.md` and `video.json`. The process returns zero only when all selected shots pass. Check simulation and video separately. An encoding failure leaves the successful simulation result intact. A failed control blocks S02a acceptance.

* `capture.json`, `manifest.json` and `Scenes.json` identify the staged build, scenario revision and inputs. The control, per-process logs, plans and `film.json` retain the build, camera, milestones, tick history and assertions.
* The probe draws nine calibration strips during normal, superfast and paused rendering. Each encodes the low 16 bits of both frame and tick. The runner reads the pixels back and rejects mismatches or visible markers in the footage. Calibration PNGs are separate from frame zero.
* The runner checks contiguous filenames, PNG structure, dimensions, checksums, scene contrast, motion, sample delays and drift. A gap over three frame periods or drift over two frames fails the take. On pause, compare ticks, cargo ownership, animation phase and sampled lane pixels, then require movement again. The pixel checks are sampling tests. Review composition and readability on the contact sheets.
* `frames.json` records the source and individual PNG digests. `commands.jsonl`, `version.stdout.txt`, the probe output and `ssim.txt` document encoding. The runner verifies one silent H.264 yuv420p stream, faststart, all presentation timestamps, duration and frame count. It decodes the entire movie against the filtered source frames and requires SSIM of at least 0.90 on each frame.
* Each successful shot produces `clip.mp4`, `poster.webp` and `sheet.png`. A complete successful batch adds `gallery.json` with relative media paths, checksums, build and scene identities, events and edits. Keep profiles, logs and raw frames private.

To reshoot a single scene, use `--video --shot transfer`. To rebuild a movie from the **original capture** without launching the game, pass its 32-character run ID and one or more shot names.

```powershell
dotnet run --project Tests/Runner -c Release -- --reencode <run-id> --shot transfer
```

Keep the original run at its recorded path with the plans, traces, logs, checksums and PNGs. Re-encoding checks that evidence, uses the archived plan and writes to another run directory. It needs a verified simulation and frame receipt. Reshoot when evidence is missing, a frame has changed or the simulation failed. A new recording can vary with timing and pawn AI. Do not mix different source builds under one version.
