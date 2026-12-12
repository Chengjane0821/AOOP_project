# The Forgotten Village — English presentation script

Estimated duration **7:30** · 832 spoken words · approximately 111 words per minute, including brief pauses.

## 1. The Forgotten Village: A VR-Based Mechatronics Integration System

**0:00–0:26 · 26 seconds**

Good afternoon. Imagine winning a table tennis match in a virtual village and then being asked to find a real keyboard. How does the game know when to let you continue? That question connects the three parts of our final project: a Unity application, a VR headset, and a Raspberry Pi camera service.

## 2. Presentation outline

**0:26–0:44 · 18 seconds**

I’ll introduce the village and the reason for using physical objects. Then we’ll follow one observation from the camera back to the player. We’ll finish with the game’s ending and the hardware questions that remain open.

## 3. Why use a physical object as a clue?

**0:44–1:16 · 32 seconds**

VR gives the player a reason to move, aim, and interact with a resident. A task outside the headset adds a different engineering problem. The game needs a way to decide whether the requested object appeared at a camera. We wanted the camera station to handle uncertainty in its observations and the game to remember which observations belong to which challenge.

## 4. Five challenges lead to the archive

**1:16–1:46 · 30 seconds**

The player meets the Elder, explores five houses, and helps each resident through a challenge. The Carpenter’s reaction game asks for a mouse, for example, while the Clockmaker’s rhythm game asks for a clock. The same recognition interface serves all five houses. Once the five clues are collected, the Abandoned House opens for the final investigation.

## 5. Overall system architecture

**1:46–2:36 · 50 seconds**

Read this diagram from the left. The Windows PC is where we develop the Unity project and build the Android application. In desktop play, Unity on the PC can request recognition directly. In standalone VR, the same client code runs on the Quest and addresses the Pi itself. The arrow between PC and Quest shows deployment, which happens before standalone play. On the right, a camera connected to the Pi supplies frames to a local detector. Only the recognition result needs to travel back. The running copy of Unity owns the player’s progress.

## 6. Device responsibilities

**2:36–3:08 · 32 seconds**

On the PC, keyboard and mouse input let a developer play through the same quest logic. On the Quest, OpenXR supplies head and controller poses, and the interaction toolkit turns selections into game actions. The Pi has a narrower job: capture frames, identify the requested object, and keep the supporting snapshot. That division lets the two game clients use the same camera service.

## 7. How Unity requests a camera observation

**3:08–4:03 · 55 seconds**

A player starts a scan after meeting the conditions for that house. Unity sends an HTTP POST containing a new request identifier, the house identifier, and the expected object. FastAPI accepts the job and returns immediately, so the player can bring the object into view. Unity then polls for that same identifier. A pending response means the worker is still looking. A successful response carries the class, confidence, frame count, time, and snapshot filename. Both endpoints require the configured token. The server defaults to loopback, so a deployment must bind it to a reachable address on the local network.

## 8. One interaction from keyboard to clue

**4:03–4:59 · 56 seconds**

Follow the Elder’s keyboard through one complete cycle. After the match, the player recovers the Elder’s memory and inspects the photograph. Starting the scan creates a request for a keyboard. The Pi reads each frame and runs the detector. By default, three consecutive frames must contain a keyboard at confidence zero point seven or higher. A qualifying sequence causes the worker to save a snapshot. When Unity receives the result, it checks the request, the house, and the evidence before saving. The player sees a confirmation and can then collect the clue. A failed scan leaves that clue available for another attempt.

## 9. System implementation

**4:59–5:34 · 35 seconds**

Two implementation details matter here. The camera has one owner, so two requests cannot compete for the same device. And if a response goes missing, Unity can retry with the same identifier without starting a second job. There is also a separate Windows serial interface for the archive latch. Its physical release command requires five live camera records. The ending demo uses simulated progress and a simulated latch.

## 10. The final game demonstration

**5:34–6:13 · 39 seconds**

On screen are two project captures: the Elder’s table tennis challenge and the laboratory inside the Abandoned House. In the final ending sequence, the player opens the archive and turns over a letter. Its signature reveals that the player is the missing researcher. Lowering the letter fades the scene to black, and the player wakes in a bedroom. The dedicated ending demo preloads the clues so an audience can see that sequence directly.

## 11. Engineering challenges and future work

**6:13–6:55 · 42 seconds**

The recorded software checks cover both sides of the interface, including a real HTTP connection on one machine. Camera and detector substitutes made those checks repeatable. The next engineering step is to exercise the five real objects under different lighting, repeat the route from a standalone headset, and record how long a scan takes. Repeated house entry also matters because an earlier Quest build encountered a scene-loading crash.

## 12. Conclusion

**6:55–7:30 · 35 seconds**

A real keyboard can become a clue because the system links a physical observation to a specific player action. The Pi supplies evidence, Unity decides when to award progress, and the headset shows the result. The same pattern could support a training exercise where a learner must identify the correct tool before moving on. Thank you. We welcome your questions.
