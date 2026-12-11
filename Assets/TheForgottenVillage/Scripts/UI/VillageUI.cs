using System;
using System.Linq;
using UnityEngine;
using TMPro;
using UnityEngine.XR.Interaction.Toolkit.UI;
namespace ForgottenVillage {
public class VillageUI : MonoBehaviour {
 public Material panelMaterial,textMaterial; public VillageGame game;public TMP_FontAsset font;public Canvas canvas;public RectTransform panel;public TextMeshProUGUI heading,body,tracker,notice,prompt;public RectTransform buttons;public bool IsOpen=>panel&&panel.gameObject.activeSelf; public TextMeshProUGUI dossier; Coroutine panelMotion; float toastUntil;int journalPage;
 public void Initialize(){canvas=GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;var rect=(RectTransform)transform;rect.sizeDelta=new Vector2(1000,760);transform.localScale=Vector3.one*.0032f;
 panel=Rect("Panel",transform,new Vector2(1000,680),new Vector2(0,0));var bg=panel.gameObject.AddComponent<UnityEngine.UI.Image>();if(panelMaterial)bg.material=panelMaterial;bg.color=new Color(.055f,.09f,.12f,.98f);
 heading=Text("Heading",panel,new Vector2(920,76),new Vector2(0,282),42);body=Text("Body",panel,new Vector2(920,300),new Vector2(0,40),28);buttons=Rect("Actions",panel,new Vector2(930,176),new Vector2(0,-232));dossier=Text("Dossier stamp",panel,new Vector2(920,26),new Vector2(0,225),15);dossier.text="FIELD DOSSIER   /   MEMORY INTERFACE CONTROLLER";dossier.alignment=TextAlignmentOptions.Left;dossier.characterSpacing=2;Rule(panel,new Vector2(920,3),new Vector2(0,208),new Color(.72f,.49f,.24f,.8f));Rule(panel,new Vector2(920,2),new Vector2(0,-329),new Color(.34f,.53f,.58f,.8f));
 tracker=Text("Quest tracker",transform,new Vector2(980,65),new Vector2(0,350),23);tracker.fontStyle=FontStyles.Bold;tracker.characterSpacing=1;notice=Text("Feedback",transform,new Vector2(980,80),new Vector2(0,-392),23);prompt=Text("Prompt",transform,new Vector2(980,45),new Vector2(0,-285),21);}
 void Rule(Transform parent,Vector2 size,Vector2 pos,Color color){var r=Rect("Brass dossier rule",parent,size,pos);var i=r.gameObject.AddComponent<UnityEngine.UI.Image>();if(panelMaterial)i.material=panelMaterial;i.color=color;i.raycastTarget=false;}
 public static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 pos){var o=new GameObject(name,typeof(RectTransform));var r=(RectTransform)o.transform;r.SetParent(parent,false);r.sizeDelta=size;r.anchoredPosition=pos;return r;}
 TextMeshProUGUI Text(string name,Transform parent,Vector2 size,Vector2 pos,int sz){var r=Rect(name,parent,size,pos);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;if(textMaterial)t.fontSharedMaterial=textMaterial;t.fontSize=sz;t.color=new Color(.95f,.92f,.84f);t.alignment=TextAlignmentOptions.Center;t.textWrappingMode=TextWrappingModes.Normal;t.raycastTarget=false;return t;}
 void EnsurePresentation(){if(panel&&!dossier){var existing=panel.Find("Dossier stamp");dossier=existing?existing.GetComponent<TextMeshProUGUI>():null;if(!dossier){dossier=Text("Dossier stamp",panel,new Vector2(920,26),new Vector2(0,225),15);dossier.text="FIELD DOSSIER / MEMORY INTERFACE CONTROLLER";dossier.alignment=TextAlignmentOptions.Left;dossier.characterSpacing=2;Rule(panel,new Vector2(920,3),new Vector2(0,208),new Color(.72f,.49f,.24f,.8f));Rule(panel,new Vector2(920,2),new Vector2(0,-329),new Color(.34f,.53f,.58f,.8f));}}if(tracker){tracker.rectTransform.anchoredPosition=new Vector2(0,350);tracker.fontSize=23;tracker.fontStyle=FontStyles.Bold;}if(notice){notice.rectTransform.anchoredPosition=new Vector2(0,-392);notice.rectTransform.sizeDelta=new Vector2(920,64);notice.enableAutoSizing=true;notice.fontSizeMin=20;notice.fontSizeMax=23;notice.textWrappingMode=TextWrappingModes.Normal;}if(prompt)prompt.rectTransform.anchoredPosition=new Vector2(0,-285);}
 // Placement belongs to an open presentation, never to an individual page.
 // The serialized panel can already be active on startup, so IsOpen alone is insufficient.
 bool presentationPlaced;
 public void InvalidatePlacement(){presentationPlaced=false;}
 void OnDisable(){InvalidatePlacement();StopPanelMotion();}
 void StopPanelMotion(){if(panelMotion!=null)StopCoroutine(panelMotion);panelMotion=null;if(panel)panel.localScale=Vector3.one;}
 void BeginPresentation(){
  if(IsOpen&&presentationPlaced)return;
  presentationPlaced=Place();
  StopPanelMotion();
  panel.gameObject.SetActive(true);
  panel.localScale=Vector3.one*.975f;
  panelMotion=StartCoroutine(PanelIn());
 }
 // Keep content geometry independent of the world-space placement session.
 void LayoutContent(){
  if(endingLayout){
   panel.sizeDelta=previousPanelSize;
   panel.anchoredPosition=previousPanelPosition;
   SetDossierDecorations(true);
   endingLayout=false;
  }
  buttons.sizeDelta=new Vector2(930,176);buttons.anchoredPosition=new Vector2(0,-232);
  heading.rectTransform.sizeDelta=new Vector2(920,76);
  heading.rectTransform.anchoredPosition=new Vector2(0,282);
  dossier.rectTransform.sizeDelta=new Vector2(920,26);
  dossier.rectTransform.anchoredPosition=new Vector2(0,225);
  body.rectTransform.sizeDelta=new Vector2(920,300);
  body.rectTransform.anchoredPosition=new Vector2(0,40);
 }
 RectTransform textPages;
 UnityEngine.UI.Button previousText,nextText;
 TextMeshProUGUI textPageNumber;
 void EnsureTextPages(){
  if(textPages)return;
  textPages=Rect("Text pages",panel,new Vector2(680,32),new Vector2(0,-132));
  previousText=CreateButton("Previous text",textPages,new Vector2(190,32),new Vector2(-225,0),20,()=>ChangeTextPage(-1));
  nextText=CreateButton("More text",textPages,new Vector2(190,32),new Vector2(225,0),20,()=>ChangeTextPage(1));
  textPageNumber=Text("Text page",textPages,new Vector2(180,32),Vector2.zero,20);
  textPages.gameObject.SetActive(false);
 }
 void ChangeTextPage(int delta){body.pageToDisplay=Mathf.Clamp(body.pageToDisplay+delta,1,Mathf.Max(1,body.textInfo.pageCount));RefreshTextPages();}
 void RefreshTextPages(){
  int count=Mathf.Max(1,body.textInfo.pageCount);body.pageToDisplay=Mathf.Clamp(body.pageToDisplay,1,count);
  textPages.gameObject.SetActive(count>1);
  previousText.interactable=body.pageToDisplay>1;nextText.interactable=body.pageToDisplay<count;
  textPageNumber.text=body.pageToDisplay+" / "+count;
 }
 // TMP pagination retains the full dialogue at its readable font size, including callers
 // that adjust body.fontSize after Show. It never changes the Canvas or panel pose.
 void LateUpdate(){
  if(tracker)tracker.gameObject.SetActive(!game.EndingLocksInput && !IsOpen && !(game.house==4 && game.player && game.player.ActivityConsumesJournalKey));
  if(prompt)prompt.gameObject.SetActive(!game.EndingLocksInput && !IsOpen);
  if(!IsOpen||!body||!textPages)return;
  if(body.havePropertiesChanged)body.ForceMeshUpdate();
  RefreshTextPages();
 }
 int objectPage=-1, cameraReturnPage=-1;
 public void Show(string title,string text){objectPage=-1;EnsurePresentation();LayoutContent();BeginPresentation();heading.text=title;heading.fontStyle=FontStyles.Bold;heading.characterSpacing=1;heading.enableAutoSizing=true;heading.fontSizeMin=30;heading.fontSizeMax=42;heading.margin=new Vector4(12,4,12,4);heading.color=new Color(1,.79f,.47f);body.enableAutoSizing=false;body.fontSize=28;body.fontStyle=FontStyles.Normal;body.color=new Color(.95f,.92f,.84f);body.alignment=TextAlignmentOptions.TopLeft;body.margin=new Vector4(24,14,24,14);body.lineSpacing=4;body.paragraphSpacing=8;body.textWrappingMode=TextWrappingModes.Normal;body.overflowMode=TextOverflowModes.Page;body.pageToDisplay=1;body.text=text;EnsureTextPages();textPages.anchoredPosition=new Vector2(0,-132);textPages.gameObject.SetActive(false);dossier.text=title.Contains("Engineering")?"ENGINEERING NOTE   /   LIVE MEASUREMENT":title.Contains("Journal")||title.Contains("CASE NOTE")?"INVESTIGATION JOURNAL   /   EVIDENCE LEDGER":"FIELD DOSSIER   /   MEMORY INTERFACE CONTROLLER";foreach(Transform t in buttons){t.gameObject.SetActive(false);Destroy(t.gameObject);}}
 System.Collections.IEnumerator PanelIn(){float t=0;while(t<1){t=Mathf.Min(1,t+Time.unscaledDeltaTime/.16f);float e=1-Mathf.Pow(1-t,3);panel.localScale=Vector3.one*Mathf.Lerp(.975f,1,e);yield return null;}panel.localScale=Vector3.one;panelMotion=null;}
 bool Place(){if(!game.player||!game.player.View)return false;var cam=game.player.View.transform;var forward=game.player.IsVR?Vector3.ProjectOnPlane(cam.forward,Vector3.up).normalized:cam.forward;if(forward.sqrMagnitude<.1f)forward=Vector3.forward;transform.position=cam.position+forward*2.4f;transform.rotation=game.player.IsVR?Quaternion.LookRotation(forward):cam.rotation;canvas.worldCamera=game.player.View;return true;}
 public void Button(string label,Action action){
  int count=0;foreach(Transform child in buttons)if(child.gameObject.activeSelf&&child.GetComponent<UnityEngine.UI.Button>())count++;
  CreateButton(label,buttons,new Vector2(295,52),new Vector2((count%3-1)*310,50-(count/3)*58),24,action);
 }
 UnityEngine.UI.Button CreateButton(string label,Transform parent,Vector2 size,Vector2 position,int fontSize,Action action){
  var r=Rect(label,parent,size,position);var image=r.gameObject.AddComponent<UnityEngine.UI.Image>();
  if(panelMaterial)image.material=panelMaterial;image.color=new Color(.13f,.27f,.31f);
  var b=r.gameObject.AddComponent<UnityEngine.UI.Button>();b.targetGraphic=image;
  b.onClick.AddListener(()=>{if(game.audioFeedback)game.audioFeedback.Click();action();});
  var text=Text("Label",r,size-new Vector2(16,4),Vector2.zero,fontSize);text.text=label;
  text.margin=new Vector4(4,2,4,2);text.enableAutoSizing=true;text.fontSizeMin=20;text.fontSizeMax=fontSize;
  return b;
 }
 public void HideForEnding(){StopPanelMotion();panel.gameObject.SetActive(false);InvalidatePlacement();notice.text="";prompt.text="";}
 public void Close(){if(game.recognition.Waiting)return;objectPage=-1;if(!game.playing){Menu();return;}StopPanelMotion();panel.gameObject.SetActive(false);InvalidatePlacement();Place();}
 public void Message(string title,string text){Show(title,text);Button("Continue",Close);}
 public void Toast(string text){notice.text=text;toastUntil=Time.unscaledTime+7;}
 public void Prompt(string text){prompt.text=text;}
 public void RefreshTracker(){if(tracker)tracker.text="THE MISSING RESEARCHER  |  "+game.Objective;}
 void Update(){if(notice&&Time.unscaledTime>toastUntil)notice.text="";if(!IsOpen&&game.player&&game.player.View){var cam=game.player.View.transform;transform.position=cam.position+cam.forward*2.4f;transform.rotation=cam.rotation;}if(!IsOpen&&!game.EndingLocksInput&&UnityEngine.InputSystem.Keyboard.current?.tabKey.wasPressedThisFrame==true)Pause();}
 public void Menu(){game.recognition.Cancel();notice.text="";prompt.text="";game.playing=false;if(EndingDemoLauncher.Active){Show("THE FORGOTTEN VILLAGE","Abandoned House ending demo");Button("Play demo",game.NewGame);Button("Quit",()=>Application.Quit());return;}Show("THE FORGOTTEN VILLAGE","A VR mystery RPG\n\nFive village clues. One missing researcher.\nFive mini-games and five real-world objects. One sealed archive chest.");Button("Start Game",game.NewGame);Button("Continue",game.Continue);Button("Settings",Settings);Button("Quit",()=>Application.Quit());}
 public void Pause(){if(EndingDemoLauncher.Active){Show("Ending demo",game.Objective);Button("Resume",Close);Button("Restart demo",game.NewGame);Button("Return to Menu",game.ReturnFromEnding);return;}var workshop=FindFirstObjectByType<ActiveWorkshopRun>();if(workshop&&workshop.Running){workshop.PauseMenu();return;}var defence=FindFirstObjectByType<PlanetaryDefenceRun>();if(defence&&defence.Running){defence.PauseMenu();return;}var grid=FindFirstObjectByType<PowerGridRun>();if(grid&&grid.Running){grid.PauseMenu();return;}var clock=FindFirstObjectByType<ClockRhythmRun>();if(clock&&clock.Running){clock.PauseMenu();return;}var flight=FindFirstObjectByType<PlaneDreamRun>();if(flight&&flight.InDream){flight.PauseMenu();return;}Show("Field journal / Pause",game.Objective+"\n\n"+game.hardware.status);Button("Resume",Close);var tennis=FindFirstObjectByType<ElderTennis>();if(tennis&&tennis.Running){Button("Restart match",tennis.StartMatch);Button("Leave table",tennis.StopMatch);}Button("Journal",Journal);Button("Inventory",Inventory);Button("Settings",Settings);Button("Save & Menu",()=>{game.Commit();Menu();});Button("Reset Progress",()=>{Show("Reset progress?","This starts a new investigation.");Button("New Game",game.NewGame);Button("Cancel",Pause);});}
 public void Settings(){Show("Settings / Safety console","VR: controller movement, snap turn and rays"+"\n"+game.hardware.status+"\nSerial: "+game.hardware.portName+" @ "+game.hardware.baud+"\nAudio: "+Mathf.RoundToInt(AudioListener.volume*100)+"%");Button("Simulation / USB",()=>{game.hardware.simulation=!game.hardware.simulation;game.hardware.Connect();Settings();});Button("Next COM port",()=>{int.TryParse(game.hardware.portName.Replace("COM",""),out int p);game.hardware.portName="COM"+(p%20+1);Settings();});Button("Connect",()=>{game.hardware.Connect();Settings();});Button("Volume -",()=>{AudioListener.volume=Mathf.Clamp01(AudioListener.volume-.1f);Settings();});Button("Volume +",()=>{AudioListener.volume=Mathf.Clamp01(AudioListener.volume+.1f);Settings();});Button("Camera settings",CameraSettings);Button("Back",()=>{if(game.playing)Pause();else Menu();});}
 public void Journal(){
  int i=journalPage;
  if(i==2){Show("CASE NOTE 03 / 05","Carpenter's House / Quick Hands Workshop\n"+(game.state.carpenterArcadeWon?"Workshop challenge COMPLETED. ":"Reach the target score in a 60-second workshop challenge. ")+(game.state.clues[2]?"Record recovered.\n\n"+VillageGame.Notes[2]:!game.state.carpenterArcadeWon?"Hit the pop-up targets, use both hands for pairs and dodge the marked obstacles.":!game.state.carpenterMemoryRecovered?"Speak to the Carpenter to recover his memory.":"Verify the requested mouse to collect the analog record."));Button("Previous",()=>{journalPage=1;Journal();});Button("Next",()=>{journalPage=3;Journal();});if(game.state.carpenterMemoryRecovered)Button("Object quest",()=>ObjectQuest(2));Button("Close",Close);return;}
  if(i==3){Show("CASE NOTE 04 / 05","Technician's House / Planetary Defence\n"+(game.state.technicianGridWon?"Planet DEFENDED. ":"Defend the planet through 20 incoming threats. ")+(game.state.clues[3]?"Record recovered.\n\n"+VillageGame.Notes[3]:!game.state.technicianGridWon?"Aim at enemy ships and Select to launch interceptors. Keep planet integrity above zero.":!game.state.technicianMemoryRecovered?"Speak to the Technician to recover his diagnostic log.":"Verify the requested cell phone to collect the software record."));Button("Previous",()=>{journalPage=2;Journal();});Button("Next",()=>{journalPage=4;Journal();});if(game.state.technicianMemoryRecovered)Button("Object quest",()=>ObjectQuest(3));Button("Close",Close);return;}
  if(i==4){Show("CASE NOTE 05 / 05", "Clockmaker's House / Rhythm repair\n"+(game.state.clockRhythmWon?"Clocks REPAIRED. ":"Strike at least "+ClockChart.RequiredHits+" of "+ClockChart.NoteCount+" notes at the gold mark. ")+(game.state.clues[4]?"Record recovered.\n\n"+VillageGame.Notes[4]:!game.state.clockRhythmWon?"Visit the Clockmaker and play the six bells.":!game.state.clockMemoryRecovered?"Speak to the Clockmaker to hear his recovered memory.":"Present the requested object to recover the timing record."));Button("Previous",()=>{journalPage=3;Journal();});Button("Next",()=>{journalPage=0;Journal();});if(game.state.clockMemoryRecovered)Button("Object quest",()=>ObjectQuest(4));Button("Close",Close);return;}
  if(i==0){Show("CASE NOTE 01 / 05", "Elder's House — Table Tennis\n"+(game.state.elderTennisWon?"Match WON. ":"Return 10 shots across 3 chances. ")+(game.state.clues[0]?"Clue recovered.\n\n"+VillageGame.Notes[0]:game.state.elderMemoryRecovered?"Inspect the photograph and verify a keyboard to collect Clue #1.":"Help the Elder recover his memory, then inspect his photograph."));Button("Previous",()=>{journalPage=4;Journal();});Button("Next",()=>{journalPage=1;Journal();});if(game.state.puzzleSolved[0])Button("Object quest",()=>ObjectQuest(0));Button("Close",Close);return;}
  if(i==1){Show("CASE NOTE 02 / 05", "Alchemist's House — Endless Sky\n"+(game.state.alchemistDreamWon?"Dream completed. ":"Survive the airplane dream for 60 active seconds. ")+(game.state.clues[1]?"Record recovered.\n\n"+VillageGame.Notes[1]:game.state.alchemistMemoryRecovered?"Verify a laptop at the camera, then collect Clue #2.":"Help the Alchemist end her recurring dream, then inspect her evidence."));Button("Previous",()=>{journalPage=0;Journal();});Button("Next",()=>{journalPage=2;Journal();});if(game.state.puzzleSolved[1])Button("Object quest",()=>ObjectQuest(1));Button("Close",Close);return;}
  string n=(i+1).ToString("00");
  string text=VillageGame.Houses[i]+"\nPuzzle: "+(game.state.puzzleSolved[i]?"COMPLETED":"not solved")+" | Object: "+ObjectQuests.Categories[i]+"\n";
  text+=game.state.ObjectVerified(i)?(game.state.objects[i].simulated?"SIMULATED evidence - not a real camera check":"CAMERA VERIFIED - "+game.state.objects[i].confidence.ToString("P0")+" confidence")+"\n":"Object verification pending\n";
  text+=game.state.clues[i]?"\nRECOVERED: "+VillageGame.Clues[i]+"\n"+VillageGame.Notes[i]:"\nSolve the puzzle, speak to the resident, present the requested object to the camera, then return to collect the clue.";
  Show("CASE NOTE "+n+" / 05",text);Button("Previous",()=>{journalPage=(journalPage+4)%5;Journal();});Button("Next",()=>{journalPage=(journalPage+1)%5;Journal();});Button("Object quest",()=>ObjectQuest(i));Button("Close",Close);
 }
 int inventoryPage;public void Inventory(){if(game.state.inventory.Count==0){Message("Inventory","Your satchel is empty. Inspect evidence and collect supplies inside the houses.");return;}inventoryPage%=game.state.inventory.Count;string id=game.state.inventory[inventoryPage];int clue=Array.IndexOf(VillageGame.Clues,id);Show("Satchel ??"+(inventoryPage+1)+" / "+game.state.inventory.Count,"[ FIELD RECORD ]\n"+id+"\n\n"+(clue>=0?VillageGame.Notes[clue]:id=="Scratched photograph"?"Six villagers. A scratched-out face. A familiar researcher's wristband.":"A collected village specimen, retained in your satchel for inspection."));Button("Previous",()=>{inventoryPage=(inventoryPage+game.state.inventory.Count-1)%game.state.inventory.Count;Inventory();});Button("Next",()=>{inventoryPage++;Inventory();});Button("Close",Close);}
 public void Dialogue(int npc){
  if(npc<0||npc>=5)return;
  game.audioFeedback?.Play(game.audioFeedback.greeting,.7f);
  if(npc==2&&game.house==2){var workshop=FindFirstObjectByType<ActiveWorkshopHouse>();if(workshop){workshop.Offer();return;}}
  if(npc==3&&game.house==3){var grid=FindFirstObjectByType<PowerGridHouse>();if(grid){grid.Offer();return;}}
  if(npc==4&&game.house==4){var clock=FindFirstObjectByType<ClockRhythmHouse>();if(clock){clock.Offer();return;}}
  if(npc==1&&game.house==1){var dream=FindFirstObjectByType<AlchemistDreamHouse>();if(dream){dream.Offer();return;}}
  if(npc==0&&game.house==0){var tennis=FindFirstObjectByType<ElderTennis>();if(tennis){tennis.Offer();return;}}
  if(game.state.elder&&game.state.puzzleSolved[npc]&&!game.state.clues[npc]){ObjectQuest(npc);return;}
  string[] lines;
  if(npc==0&&!game.state.elder)lines=new[]{"You are not from here, are you?","Something happened last night.","One of our villagers disappeared, but none of us can remember exactly what happened.","Please... investigate the village. Maybe you can discover the truth."};
  else if(game.state.clues[npc]){string[][] after={
   new[]{"You recovered our photograph. That face in the photograph wore the research wristband you carry.","I remember playing table tennis with you. Why did we forget?"},
   new[]{"The airplane has reached the horizon. I remember the experiment now.","That recurring dream was part of a memory experiment. The same signatures appear on the Carpenter's board."},
   new[]{"You recovered the analog front-end record. The inverted waveform is exactly what that common-source stage predicts.","The schematic is initialled M.I.C. The technician may know what software ran on it."},
   new[]{"Your reproduction matches both the deployed RUN and the reference-fix STOP.","That is direct software evidence. The Clockmaker's negative slack is concerning, but it does not prove what caused the event."},
   new[]{"The fifth record completes the engineering chain. Its 10 ns path has negative setup slack.","That is a credible timing risk, not a proven cause. The experiment log and faulty safety decision are stronger incident evidence."}
  };lines=after[Mathf.Clamp(npc,0,4)];}
  else {string[][] before={
   new[]{"That photograph once showed all six of us. Why was one face erased?","Come to my house. Perhaps a game of table tennis will help me remember."},
   new[]{"My dream is an endless sky. Can you guide the airplane to the horizon?","Come to my house and help me end the dream."},
   new[]{"We used to challenge each other in this workshop. How quick are your hands?","Hit the toy targets, work with both hands and dodge the beams. Let us play!"},
   new[]{"My workshop lost power that night. The machines may still hold our missing records.","Come to my house. Help me reconnect the generators and restart the workshop."},
   new[]{"All my clocks stopped that night. Their rhythm might help me remember.","Come to my house. Help me ring the bells and repair the clocks."}
  };lines=before[Mathf.Clamp(npc,0,4)];}
  int index=0;Action advance=null;advance=()=>{if(index>=lines.Length){if(npc==0){game.state.elder=true;game.Commit();}Close();return;}Show(npc==0?"Village Elder":VillageGame.Houses[npc].Replace("'s House",""),lines[index++]);Button(index==lines.Length?"Finish conversation":"Next",advance);};advance();
 }
 public void InvestigateObject(int id){
  if (!game.state.ObjectVerified(id) && !game.recognition.Waiting) game.recognition.Begin(id);
  ObjectQuest(id);
 }
 public void RefreshObjectQuest(int house){if(IsOpen&&objectPage==house)ObjectQuest(house);}
 public void ObjectQuest(int id){
  if(id<0||id>=5)return;
  bool solved=game.state.CanInvestigate(id),verified=game.state.ObjectVerified(id);
  string text=VillageGame.Houses[id]+" requests a "+ObjectQuests.Categories[id]+" - "+ObjectQuests.Roles[id]+".\n\n";
  if(id==0 && game.state.photograph)text+="Six villagers stand around the controller. One face has been scratched away. The figure wears a researcher's wristband identical to yours.\n\n";
  if(!solved && game.state.puzzleSolved[id])text+="Speak to the resident and inspect the recovered evidence first.";
  else if(!solved)text+=id==2?"Complete the Carpenter's Quick Hands challenge first.":id==3?"Win Planetary Defence first.":id==4?"Repair the clocks in the rhythm game first.":"Complete the engineering puzzle first.";
  else if(verified)text+=(game.state.objects[id].simulated?"SIMULATED VERIFICATION\nNo real camera evidence was captured.":"CAMERA VERIFIED\nEvidence snapshot saved on the Pi.")+"\n\n"+(game.state.clues[id]?"Your clue is already in the journal.":"Welcome back. Collect the resident's clue to complete this house.");
  else if(game.recognition.ActiveQuest==id)text+=game.recognition.status;
  else text+="Start verification, remove your headset, and show the object to the fixed camera. Return to VR after verification.\n\n"+game.recognition.status;
  Show("Object quest - "+ObjectQuests.Categories[id],text);objectPage=id;
  if(solved){
   if(game.state.CanClaim(id)&&!game.state.clues[id])Button("Collect clue",()=>{if(game.Award(id))ObjectQuest(id);});
   if(!verified&&!game.recognition.Waiting)
    Button("Start verification",()=>{game.recognition.Begin(id);ObjectQuest(id);});
   if(game.recognition.simulation&&game.recognition.ActiveQuest==id)
    { Button("Mock outcome: "+game.recognition.mockOutcome,()=>{game.recognition.mockOutcome=(MockOutcome)(((int)game.recognition.mockOutcome+1)%6);ObjectQuest(id);});
    Button("Simulate detection",()=>{game.recognition.SimulateDetection(ObjectQuests.Categories[id]);ObjectQuest(id);}); }
  }
  if(game.recognition.Waiting)Button("Cancel verification",()=>{game.recognition.Cancel();ObjectQuest(id);});
  Button("Camera settings",CameraSettings);Button("Close",()=>{game.recognition.Cancel();Close();});
 }
 public void CameraSettings(){
  cameraReturnPage=objectPage;
  DrawCameraSettings();
 }
 void DrawCameraSettings(){
  game.recognition.Cancel();
  Show("Object camera connection","Mode: "+(game.recognition.simulation?"SIMULATION - no camera evidence":"LIVE Raspberry Pi camera")+"\nEnter the Pi service URL and its access token. The token is kept only for this session. Switch modes in the village.\n"+game.recognition.status+"");
  // Reserve separate bands for explanatory text, text paging, and both input fields.
  body.rectTransform.sizeDelta=new Vector2(920,150);body.rectTransform.anchoredPosition=new Vector2(0,115);
  textPages.anchoredPosition=new Vector2(0,14);
  var address=ConnectionField("Camera URL",game.recognition.endpoint,-44,false);
  var token=ConnectionField("Access token",game.recognition.accessToken,-108,true);
  Button("Apply connection",()=>{game.recognition.endpoint=address.text.Trim().TrimEnd('/');game.recognition.accessToken=token.text;if(cameraReturnPage>=0)InvestigateObject(cameraReturnPage);else Settings();});
  Button("Simulation / Live",()=>{game.recognition.endpoint=address.text.Trim().TrimEnd('/');game.recognition.accessToken=token.text;game.recognition.SetSimulation(!game.recognition.simulation);DrawCameraSettings();});
  Button("Test connection",()=>{game.recognition.endpoint=address.text.Trim().TrimEnd('/');game.recognition.accessToken=token.text;game.recognition.TestConnection();});
  Button("Back",()=>{if(cameraReturnPage>=0)ObjectQuest(cameraReturnPage);else Settings();});
 }
 TMP_InputField ConnectionField(string name,string value,float y,bool secret){
  var rect=Rect(name,buttons,new Vector2(880,48),new Vector2(0,y-buttons.anchoredPosition.y));
  var background=rect.gameObject.AddComponent<UnityEngine.UI.Image>();background.color=new Color(.12f,.2f,.24f);if(panelMaterial)background.material=panelMaterial;
  var input=rect.gameObject.AddComponent<TMP_InputField>();var label=Text("Value",rect,new Vector2(850,44),Vector2.zero,23);label.alignment=TextAlignmentOptions.MidlineLeft;
  rect.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();input.lineType=TMP_InputField.LineType.SingleLine;input.textViewport=rect;input.textComponent=label;input.contentType=secret?TMP_InputField.ContentType.Password:TMP_InputField.ContentType.Standard;input.characterLimit=256;input.text=value;
  return input;
 }
 public void OpenArchive(){
  if(game.state.Authorized){
   Show("The archive chest","The latch is ready to release. A sealed letter lies inside.");
   Button("Read sealed letter",()=>game.Finish());
   Button("Close",Close);
   return;
  }
  string instruction=game.state.evidence.All(read=>read)
   ?"The records are complete. Recover the controller diagnostics from the Technician to release the latch."
   :"Review the laboratory records to release the latch and read the sealed letter.";
  Show("The archive chest",instruction);
  string[] records={"Recovered records","Software and runtime","Timing analysis","Incident sequence"};
  for(int i=0;i<records.Length;i++){
   int record=i;
   Button(records[i]+(game.state.evidence[i]?" (read)":""),()=>game.Review(record,OpenArchive));
  }
  Button("Close",Close);
 }
 public void LetterPage(string text,int page){
  Show("A letter in your handwriting",text);
  dossier.text=$"SEALED LETTER   /   PAGE {page} OF 2";
  body.fontStyle=FontStyles.Italic;
  body.color=new Color(1f,.94f,.81f);
 }
 bool endingLayout;
 Vector2 previousPanelSize,previousPanelPosition;
 void SetDossierDecorations(bool visible){
  dossier.gameObject.SetActive(visible);
  foreach(Transform child in panel)
   if(child.name=="Brass dossier rule")child.gameObject.SetActive(visible);
 }
 public void Ending(){
  Show("The End","");
  endingLayout=true;
  previousPanelSize=panel.sizeDelta;
  previousPanelPosition=panel.anchoredPosition;
  panel.sizeDelta=new Vector2(980,208);
  panel.anchoredPosition=new Vector2(0,-190);
  SetDossierDecorations(false);
  heading.rectTransform.anchoredPosition=new Vector2(0,62);
  body.rectTransform.anchoredPosition=new Vector2(0,4);
  body.rectTransform.sizeDelta=new Vector2(920,46);
  body.alignment=TextAlignmentOptions.Center;
  body.margin=Vector4.zero;
  body.fontSize=21;
  body.overflowMode=TextOverflowModes.Ellipsis;
  buttons.anchoredPosition=new Vector2(0,-105);
  Button("Return to Menu",game.ReturnFromEnding);
  Button("Replay",game.NewGame);
  Button("Retry chest latch",()=>{game.hardware.RequestGate(game.state);body.text=game.hardware.status;});
 }
}
}




