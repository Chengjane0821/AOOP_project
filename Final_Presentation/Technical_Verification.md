# The Forgotten Village — technical verification

This document traces the final course presentation to the project working tree and its saved evidence. The final source revision inspected was `dffef65` (“final demo”). The local build settings also contain subsequent working-tree changes. All test counts below are historical. No new game or hardware tests were run for the presentation.

## Devices and deployment

| Device | Inputs, processing, and outputs | Implementation evidence |
|---|---|---|
| Windows PC | Authors scenes, runs Unity in the Editor or desktop mode, and builds an Android APK. Keyboard and mouse drive the desktop player. When the PC hosts the game, its Unity client handles evidence requests and saves progress locally. | `ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json`, `Assets/TheForgottenVillage/Scripts/Player/VillagePlayer.cs` (Awake, View), `Assets/TheForgottenVillage/Scripts/Editor/QuestBuildAutomation.cs` (Build). |
| Meta Quest 3S | Android OpenXR client. Head and controller poses drive rendering and interaction through the XR rig. In standalone play the headset runs the Unity game and can address the Pi directly. PC-to-headset USB deployment is documented. | `Verification/quest-vr-live-log.txt` identifies the device. See `Assets/XR/`, `Assets/XRI/`, `VillagePlayer.cs`, and `RASPBERRY_PI_SETUP_AND_PLAY_GUIDE.md`. |
| Raspberry Pi recognition station | Receives a verification request, captures camera frames, runs CPU inference in a worker process, saves a local JPEG, and returns JSON evidence. The deployment guide targets Raspberry Pi OS Bookworm ARM64. Pi 4/5 are candidate boards. Installed board and camera models are TBD. | `raspberry_pi/app/camera.py` (Camera.open, read), `detector.py` (Detector.load, predict), `worker.py` (worker_main, ProcessEngine.run), `verification.py` (verify), `evidence.py` (save_snapshot). |

The desktop and standalone routes are alternative Unity runtime locations. The recognition code contains one configured service endpoint. Each client can contact that endpoint itself. The PC also builds and deploys the APK, which is a separate operation. The proposal describes PC-hosted VR. The specific cable or wireless streaming system for a PC-hosted headset session is TBD.

## Communication contract

Local deployment uses HTTP over TCP with JSON. The client default is `http://raspberrypi.local:8765`. The Pi service binds to `127.0.0.1:8765` by default. A LAN installation requires a reachable bind address. The physical network medium, assigned IP addresses, and successful Quest-to-Pi or PC-to-Pi field operation are TBD. The guide discusses Wi-Fi and Ethernet. All API routes check the `X-FV-Token` header. Token values are omitted.

| Exchange | Trigger | Data or outcome |
|---|---|---|
| GET /health | Player uses the connection check | Camera and model status, readiness, busy state, protocol version. An HTTP response alone does not establish readiness. |
| POST /verify | Eligible player starts verification | JSON request_id, house_id, expected_object. A request ID has 32 hexadecimal characters. HTTP 202 acknowledges the job. |
| GET /verify/{id} | Unity polls the same job while waiting | Returns pending or a terminal status. Successful JSON carries requestId, questIndex, objectName, confidence, frames, capturedUtc, snapshot, simulated and status. The snapshot field holds a filename. Image bytes stay at the station. |
| Optional serial command and acknowledgment | Authorized archive release in Windows live-latch mode | Newline-delimited GATE:OPEN and ACK:GATE:OPEN. The PC also accepts button and potentiometer readings. Defaults are COM3 and 115200 baud. Physical operation is TBD. |

Client code is in `Assets/TheForgottenVillage/Scripts/Hardware/ObjectRecognitionClient.cs` (Begin, Poll, Configure, CheckHealth, Receive, Fail, Cancel). The coroutine waits 0.75 seconds before each poll and uses a five-second per-request timeout by default. It retries a POST up to three times with the same ID. Its nominal pending-job deadline is 120 seconds. These are configuration values, not latency measurements.

Server code is in `raspberry_pi/app/main.py` (create_app, authorize, health, submit, poll), `schemas.py`, `catalog.py`, `service.py` (VerificationService.submit, execute, get, prune), and `config.py`. The service validates house-to-object mappings and returns the cached job for identical submissions. Conflicting ID reuse returns 409. Busy or full returns 429. The default completed-result lifetime is 600 seconds with a maximum of 128 cached jobs. A single worker owns the camera. CSI uses Picamera2 and USB uses OpenCV. The service targets Ultralytics YOLO11n on CPU. The configured model path is external to versioned source, and the checkout contains no trained weights in the Pi models directory.

## One complete interaction

All Unity paths in this section are relative to `Assets/TheForgottenVillage/Scripts/`.

1. The Elder’s table tennis victory, memory recovery and photograph inspection enable the keyboard investigation. `Core/VillageSave.cs` defines CanInvestigate and CanClaim. `UI/VillageUI.cs` starts or displays the job in InvestigateObject and ObjectQuest.
2. `Hardware/ObjectRecognitionClient.cs` creates a GUID in Begin. Poll submits the house and expected object to the Pi and queries the job until it finishes or fails.
3. In `raspberry_pi/app/verification.py`, verify repeatedly calls Camera.read and Detector.predict. Stability.observe in `stability.py` requires a matching sequence. Defaults are at least 0.70 confidence in three consecutive frames. A successful result records the minimum confidence across the qualifying sequence and a saved JPEG. The default inference time limit is 45 seconds.
4. Unity checks the returned ID, house, class, mode, confidence, frame count, snapshot name and timestamp. See `Hardware/ObjectRecognitionProtocol.cs` (ObjectQuests.Accept, ObjectEvidence.ValidFor) and ObjectRecognitionClient.Receive. A valid result is committed and the object quest UI refreshes.
5. The player selects Collect clue. `Core/VillageGame.cs` (Award) checks CanClaim, updates the inventory, saves and raises ClueCollected. Live and mock observations are tied to separate save modes. The game opens the final house only when all five clues still satisfy their prerequisites.

## Final game and demonstration scope

The five implemented challenge/object pairs are Elder table tennis/keyboard, Alchemist flight/laptop, Carpenter Quick Hands/mouse, Technician Planetary Defence/cell phone, and Clockmaker rhythm/clock. The mappings come from ObjectQuests.HouseIds and Categories. The relevant gameplay scripts are under `Assets/TheForgottenVillage/Scripts/TableTennis/ElderTennis.cs`, `PlaneDream/`, `ActiveWorkshop/`, `PowerGrid/PlanetaryDefenceRun.cs`, and `ClockRhythm/`. Legacy power-grid and bridge code remains in the tree. The final presentation follows the active games described by the UI and the project report.

The ending requires archive authorization, the four laboratory records, and the controller diagnostics in VillageSave.Authorized. VillageGame.Finish and ReadLetterSignature reveal the archive and the two-page letter. VillageEnding.Play, Sequence and WakeUp fade the view, instantiate the furnished bedroom, restore the viewpoint and mark completion. These final methods are in `Assets/TheForgottenVillage/Scripts/Core/VillageGame.cs` and `VillageEnding.cs`.

The dedicated Editor shortcut is `Assets/TheForgottenVillage/Scripts/Editor/EndingDemoMenu.cs` (Play). `Core/EndingDemoLauncher.cs` (Awake, CreateProgress) seeds simulated object records and completed prerequisites. `Hardware/HardwareConsole.cs` (Start, RequestGate, SerialLoop, Receive) implements the separate optional serial route. PhysicalChestAuthorized requires five live records for a physical command. The virtual letter can still open without a physical ACK. The demo deliberately simulates the latch.

At inspection time, `ProjectSettings/EditorBuildSettings.asset` enabled only AbandonedHouse. The full-game scene set and the Editor ending shortcut are distinct from that selected build configuration. `Builds/ForgottenVillage-Quest.apk` exists, and `Verification/quest-build-result.txt` records a successful build with zero errors. A December 11 build exception also appears in `Verification/editor-errors.txt`. The evidence does not identify a complete successful playthrough of the current APK.

## Saved evidence and outstanding questions

| Evidence | Scope |
|---|---|
| `Verification/recognition-python.xml`, `recognition-editmode.xml`, `recognition-validation.md` | Archived run: 51 Python tests passed and 127 Unity EditMode tests passed. The loopback transport test used a real Uvicorn socket with a substitute recognition engine. |
| `Verification/quest-elder-diagnosis.md`, `quest-vr-live-log.txt` | Recorded Quest 3S execution and an earlier native scene-loading failure. A clean rebuild was documented. Repeated house entry on the final target is TBD. |
| `Verification/raspberry-pi-hardware-acceptance.md` | Acceptance checklist. Physical camera model, inference accuracy, end-to-end recognition time, all five real objects, LAN field run and physical latch demonstration remain TBD. |
| `Verification/active-workshop-single-preview.png`, `npc-rpgpp_lt_scene_1.0.png`, `elder-tennis-play-preview.png`, `copied-house-5.png` | Actual project captures used on slides 3, 4 and 10. The laboratory image shows the archive location. The final bedroom transition is described from the final source. |
| `Do you remember V=IR.pdf`, `team_division.md` | The proposal identifies National Yang Ming Chiao Tung University and Mechatronics and XR Lab. The team division lists Jane and Jemmy. Formal department and instructor are TBD. |

## Visual reference

The 24-slide `FCML_Report.pptx` supplied the 16:9 white canvas, near-black Aptos Display titles, Aptos body text, thin gray title rule, and small bottom-right page numbers. Its outline engineering blocks and blue figure labels guided the editable diagrams. Additional muted colors identify the Pi and headset consistently. PowerPoint slide text, labels, diagram boxes and connectors are editable. Gameplay figures are embedded project images.
