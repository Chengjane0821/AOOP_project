using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace ForgottenVillage.Editor {
// Real Play Mode scene/physics integration checks. Fixtures position balls/paddles;
// these checks do not claim that a human wore a headset or physically swung a controller.
[InitializeOnLoad] public static class ElderTennisChecks {
 static IEnumerator run;static int frame;static StringBuilder report;static readonly List<string> errors=new List<string>();
 static bool endingOnly;
 static ElderTennisChecks(){EditorApplication.update+=Tick;Application.logMessageReceived+=(m,s,t)=>{if(SessionState.GetBool("ELDER_TEST_ACTIVE",false)&&(t==LogType.Error||t==LogType.Exception||t==LogType.Assert))errors.Add(m);};}
 [MenuItem("Forgotten Village/Test Elder tennis and RPG progression")]
 public static void Request()=>StartSuite(false);
 [MenuItem("Forgotten Village/Test Dollhouse ending")]
 public static void RequestEnding()=>StartSuite(true);
 static void StartSuite(bool onlyEnding){EditorSceneManager.OpenScene("Assets/Scenes/rpgpp_lt_scene_1.0.unity");SessionState.SetBool("ELDER_ENDING_ONLY",onlyEnding);SessionState.SetBool("ELDER_TEST_PENDING",true);EditorApplication.isPlaying=true;}
 static void Tick(){if(!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
  if(SessionState.GetBool("ELDER_TEST_PENDING",false)&&Time.frameCount>12){SessionState.SetBool("ELDER_TEST_PENDING",false);SessionState.SetBool("ELDER_TEST_ACTIVE",true);errors.Clear();report=new StringBuilder();endingOnly=SessionState.GetBool("ELDER_ENDING_ONLY",false);run=endingOnly?RunEnding():Run();}
  if(run==null||frame==Time.frameCount)return;frame=Time.frameCount;
  try{if(!run.MoveNext())Finish(null);}catch(Exception e){Finish(e);}
 }
 static string ReportPath=>endingOnly?"Temp/dollhouse-ending-playmode":"Verification/elder-tennis-playmode";
 static void Finish(Exception failure){report.AppendLine(failure==null?"PASS: integrated Play Mode suite completed":"FAIL: "+failure);foreach(var e in errors)report.AppendLine("Runtime error: "+e);report.AppendLine("Scope: real Unity scenes and physics, scripted input/contact fixtures. No physical Quest/Arduino/camera testing.");File.WriteAllText(ReportPath+".txt",report.ToString());SessionState.SetBool("ELDER_TEST_ACTIVE",false);run=null;VillageStorage.overridePath=null;if(endingOnly&&Application.isBatchMode)EditorApplication.Exit(failure==null?0:1);else EditorApplication.isPlaying=false;}
 static void Check(bool condition,string message){if(!condition)throw new Exception(message);report.AppendLine("PASS: "+message);File.WriteAllText(ReportPath+"-progress.txt",report.ToString());}
 static IEnumerable<object> Wait(float seconds){float end=Time.realtimeSinceStartup+seconds;while(Time.realtimeSinceStartup<end)yield return null;}
 static IEnumerable<object> Transition(VillageGame g){float end=Time.realtimeSinceStartup+30;while(g.transitions.Busy){if(Time.realtimeSinceStartup>end)throw new Exception("Scene transition timed out");yield return null;}yield return null;}
 static void Button(VillageGame g,string name){var b=g.ui.buttons.GetComponentsInChildren<UnityEngine.UI.Button>().First(x=>x.gameObject.activeSelf&&x.name==name);b.onClick.Invoke();}
 static void Serve(ElderTennis t){typeof(ElderTennis).GetMethod("Serve",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(t,null);}
 static void ContactFixture(ElderTennis t,float height){
  Serve(t);t.playerPaddle.enabled=false;
  var p=t.transform.TransformPoint(new Vector3(0,height,-1.25f));var rb=t.playerPaddle.GetComponent<Rigidbody>();rb.position=p-Vector3.forward*.04f;rb.rotation=t.transform.rotation;
  t.playerPaddle.MoveAI(p,t.transform.rotation);
  t.TableBounce(t.transform.TransformPoint(new Vector3(0,.78f,-.8f)));
  t.ball.Serve(p+Vector3.forward*.08f,new Vector3(0,-.5f,-3));Physics.SyncTransforms();
 }
 static IEnumerator Run(){
  VillageStorage.overridePath=Path.GetFullPath("Verification/elder-tennis-test-save.json");var g=UnityEngine.Object.FindFirstObjectByType<VillageGame>();Check(g&&g.transitions,"Main village systems present");g.hardware.simulation=true;g.hardware.Connect();g.recognition.SetSimulation(true);g.NewGame();g.ui.Close();g.ui.Dialogue(0);for(int i=0;i<4;i++){g.ui.buttons.GetComponentsInChildren<UnityEngine.UI.Button>().First(b=>b.gameObject.activeSelf).onClick.Invoke();yield return null;}Check(g.state.elder,"Village Elder quest introduction retained");g.Enter(0);foreach(var w in Transition(g))yield return w;
  var t=UnityEngine.Object.FindFirstObjectByType<ElderTennis>();Check(t&&t.game==g&&g.ui.IsOpen,"House entry automatically opens Elder conversation");Check(!UnityEngine.Object.FindFirstObjectByType<EngineeringStation>(),"No divider station remains in Elder house");Check(!t.photograph.activeSelf,"Photograph locked before victory");g.InspectPhoto();Check(!g.state.clues[0]&&!g.state.photograph,"Early photograph call cannot award clue");Button(g,"Maybe later");Check(!g.ui.IsOpen&&!t.Running,"Maybe later safely closes conversation");g.ui.Dialogue(0);Button(g,"Let's play!");Check(t.Running&&g.player.ActivityLocksMovement,"Let's play starts match and reserves swing space");foreach(var w in Wait(3.2f))yield return w;Check(t.RallyActive,"Start countdown launches physical serve");VillageAutomation.Capture(g,"elder-tennis-play-preview");Check(!t.ball.Body.isKinematic&&t.ball.Body.useGravity,"Ball uses dynamic Unity physics");
  g.ui.Pause();foreach(var w in Wait(.1f))yield return w;var parked=t.ball.Body.position;foreach(var w in Wait(.2f))yield return w;Check(t.ball.Body.isKinematic&&Vector3.Distance(parked,t.ball.Body.position)<.001f,"Pause freezes the physical rally");Button(g,"Resume");foreach(var w in Wait(.05f))yield return w;Check(!t.ball.Body.isKinematic&&t.RallyActive,"Resume restores physical rally");
  foreach(var w in Wait(2.5f))yield return w;Check(t.rules.remaining==2,"Miss consumes one chance");
  t.StartMatch();ContactFixture(t,1.35f);foreach(var w in Wait(.08f))yield return w;
  Check(t.rules.hits==1,"Physical paddle contact scores once");
  t.StartMatch();for(int i=0;i<3;i++){Serve(t);t.TableBounce(t.transform.TransformPoint(new Vector3(0,.78f,-.8f)));t.BallOut();}
  Check(!t.Running&&t.rules.remaining==0,"Third miss ends challenge");Button(g,"Retry match");
  Check(t.rules.hits==0&&t.rules.remaining==3,"Retry restores counters");
  ContactFixture(t,1.35f);for(int i=0;i<9;i++)t.rules.PlayerHit();
  foreach(var w in Wait(.08f))yield return w;
  Check(g.state.elderTennisWon&&g.ui.heading.text.Contains("remember"),"Match victory triggers memory dialogue");Check(!t.photograph.activeSelf&&!g.state.clues[0],"Victory alone does not award evidence");Button(g,"Look at the photograph");Check(t.photograph.activeSelf,"Memory acknowledgment unlocks photograph");t.photograph.GetComponentInChildren<VillageInteractable>().Activate();Check(g.recognition.ActiveQuest==0&&!g.state.clues[0],"Photograph starts keyboard verification");Check(g.recognition.SimulateDetection("keyboard"),"Test keyboard evidence accepted");Button(g,"Collect clue");Check(g.state.clues[0]&&g.state.inventory.Contains(VillageGame.Clues[0]),"Verified keyboard unlocks Clue #1 and inventory");int count=g.state.inventory.Count;g.InspectPhoto();Check(g.state.inventory.Count==count,"Repeated inspection cannot duplicate inventory");g.ui.Journal();Check(g.ui.body.text.Contains("Table Tennis"),"Journal describes official Elder challenge");g.Exit();foreach(var w in Transition(g))yield return w;Check(!g.player.ActivityLocksMovement,"House exit restores locomotion");Check(VillageStorage.Load().clues[0],"Actual JSON save and scene unload preserve Elder completion");Check(!g.state.Unlocked,"Elder clue alone does not unlock Abandoned House");g.Enter(0);foreach(var w in Transition(g))yield return w;
  t=UnityEngine.Object.FindFirstObjectByType<ElderTennis>();Check(t.photograph.activeSelf&&g.state.clues[0],"Reentering Elder house restores unlocked evidence");g.Exit();foreach(var w in Transition(g))yield return w;
  for(int i=1;i<5;i++){
   g.Enter(i);foreach(var w in Transition(g))yield return w;if(i==1){foreach(var step in PlaneDreamChecks.CompleteAlchemist(g))yield return step;Check(g.state.clues[1],"Alchemist dream completes through full survival and evidence");g.Exit();foreach(var step in Transition(g))yield return step;continue;}if(i==2){foreach(var step in ActiveWorkshopPlayChecks.CompleteCarpenter(g))yield return step;Check(g.state.clues[2],"Quick Hands challenge and object evidence recover third clue");g.Exit();foreach(var step in Transition(g))yield return step;continue;}if(i==3){foreach(var step in ImportedMiniGamePlayChecks.CompleteTechnician(g))yield return step;Check(g.state.clues[3],"Planetary Defence and object evidence recover fourth clue");g.Exit();foreach(var step in Transition(g))yield return step;continue;}if(i==4){foreach(var step in ClockRhythmPlayChecks.CompleteClockmaker(g))yield return step;Check(g.state.clues[4],"Clock rhythm and object evidence recover fifth clue");g.Exit();foreach(var step in Transition(g))yield return step;continue;}Check(UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Count(c=>c.enabled)==1,"One active camera in house "+i);Check(UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(c=>c.enabled)==1,"One active audio listener in house "+i);var s=UnityEngine.Object.FindFirstObjectByType<EngineeringStation>();Check(s&&s.topic==i,"Original engineering station retained in house "+i);s.Open();
   if(i==1)s.setting=5000;if(i==2)s.setting=6750;if(i==3){s.referenceFix=false;s.Diagnostic();s.referenceFix=true;s.Diagnostic();}if(i==4){s.setting=10;s.Measure();s.setting=11.5f;}
   Check(s.Validate()&&g.state.puzzleSolved[i],"Other house puzzle still solves "+i);Check(!g.Award(i),"Other house still requires camera evidence "+i);
   g.recognition.simulation=true;g.recognition.Begin(i);g.recognition.SimulateDetection(ObjectQuests.Categories[i]);Check(g.Award(i),"Other house simulated object quest awards original clue "+i);g.Exit();foreach(var w in Transition(g))yield return w;
  }
  foreach(var step in VerifyEnding(g))yield return step;
 }
 static IEnumerator RunEnding(){
  VillageStorage.overridePath=Path.GetFullPath("Temp/dollhouse-ending-"+Guid.NewGuid().ToString("N")+".json");
  var g=UnityEngine.Object.FindFirstObjectByType<VillageGame>();
  Check(g&&g.transitions,"Playable village scene has its shared game systems");
  g.hardware.simulation=true;
  g.hardware.Connect();
  g.recognition.SetSimulation(true);
  g.NewGame();
  var state=g.state;
  state.elder=state.photograph=state.elderTennisWon=state.elderMemoryRecovered=true;
  state.alchemistDreamWon=state.alchemistMemoryRecovered=state.alchemistEvidenceInspected=true;
  state.carpenterArcadeWon=state.carpenterMemoryRecovered=true;
  state.technicianGridWon=state.technicianMemoryRecovered=state.faultyTest=state.fixedTest=true;
  state.clockRhythmWon=state.clockMemoryRecovered=true;
  for(int i=0;i<state.clues.Length;i++){
   state.clues[i]=state.puzzleSolved[i]=true;
   state.objects[i]=new ObjectEvidence{
    requestId=Guid.NewGuid().ToString("N"),objectName=ObjectQuests.Categories[i],
    capturedUtc=DateTimeOffset.UtcNow.ToString("O"),confidence=1,frames=3,simulated=true,snapshot=""
   };
  }
  foreach(var step in VerifyEnding(g))yield return step;
 }
 static IEnumerable<object> Until(Func<bool> condition,string description){
  float timeout=Time.realtimeSinceStartup+15;
  while(!condition()){
   if(Time.realtimeSinceStartup>timeout)throw new Exception("Timed out: "+description);
   yield return null;
  }
 }
 static IEnumerable<object> VerifyEnding(VillageGame g){
  Check(g.state.Unlocked,"All five clues unlock Abandoned House");
  g.Enter(5);
  foreach(var step in Transition(g))yield return step;
  var house=g.transitions.Current;
  Check(house&&house.archiveChest,"Abandoned House has a configured archive chest");
  var chest=house.archiveChest;
  var origin=chest.TransformPoint(new Vector3(0,.6f,1f));
  var direction=chest.TransformPoint(new Vector3(0,.25f,0))-origin;
  Check(Physics.Raycast(origin,direction,out var hit,2f)&&hit.collider.transform.IsChildOf(chest),"Desktop ray reaches the chest");
  Check(g.interactionManager.TryGetInteractableForCollider(hit.collider,out var interactable)&&
   ReferenceEquals(interactable,chest.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>()),"XR manager registers the same chest collider");
  hit.collider.GetComponentInParent<VillageInteractable>().Activate();
  foreach(string record in new[]{"Recovered records","Software and runtime","Timing analysis","Incident sequence"}){
   Button(g,record);
   Button(g,"Continue");
  }
  Check(g.state.Authorized&&!g.state.ended,"The final record unlocks the letter while leaving the ending unplayed");
  Button(g,"Read sealed letter");
  var lid=chest.Find("Chest_Traditional_Lid");
  foreach(var step in Until(()=>Quaternion.Angle(lid.localRotation,Quaternion.identity)>65,"archive lid opens"))yield return step;
  Button(g,"Turn the page");
  g.ui.body.ForceMeshUpdate();
  Check(g.ui.body.textInfo.pageCount==1&&g.ui.body.text.Contains("I am the missing researcher"),"Identity reveal fits on the page before Lower the letter");
  Check(g.hardware.lastCommand=="GATE:OPEN","Arduino simulation still receives final gate command");
  Button(g,"Lower the letter");
  Check(g.EndingLocksInput&&!g.ui.IsOpen,"Lowering the letter starts the cutscene and locks gameplay");
  foreach(var step in Until(()=>GameObject.Find("Wake-up dialogue"),"first Wake up line"))yield return step;
  var voice=GameObject.Find("Wake-up dialogue").GetComponentInChildren<TMPro.TextMeshProUGUI>();
  var blackout=voice.GetComponentInParent<Canvas>().transform.Find("Blackout").GetComponent<UnityEngine.UI.Image>();
  foreach(var step in Until(()=>voice&&voice.text=="Wake up...\nWake up.","second Wake up line"))yield return step;
  Check(Mathf.Approximately(blackout.color.a,1)&&g.house==5,"Both wake-up lines appear at full blackout before the room changes");
  foreach(var step in Until(()=>g.ui.heading.text=="The End","bedroom finale"))yield return step;
  var room=GameObject.Find("Ending Bedroom");
  var bed=room?room.transform.Find("SM_LPI_Bed_Double_01.001"):null;
  Check(bed&&Vector3.Distance(bed.position,g.player.View.transform.position)<1.5f,"The player wakes above the Dollhouse bed");
  var bedroomScene=room.scene;
  Check(SceneManager.GetActiveScene()==bedroomScene&&g.house==-1&&!SceneManager.GetSceneByName("AbandonedHouse").isLoaded,"Bedroom lighting is isolated and the Abandoned House has unloaded");
  Check(room.transform.Find("Bedroom front wall")&&!room.transform.Find("SM_LPI_RoomCamAim").gameObject.activeSelf,"The waking view closes the dollhouse cutaway and hides demo helpers");
  Check(g.state.ended&&VillageStorage.Load().ended&&g.ui.heading.text=="The End","The End is displayed and completion is saved");
  Button(g,"Return to Menu");
  foreach(var step in Until(()=>g.ui.heading.text=="THE FORGOTTEN VILLAGE","return to village title screen"))yield return step;
  Check(!bedroomScene.isLoaded&&!g.EndingLocksInput&&Vector3.Distance(g.player.View.transform.position,g.villageSpawn.position)<3,"Menu restores the village and releases the bedroom");
  Button(g,"Continue");
  foreach(var step in Until(()=>g.ui.heading.text=="The End","completed-save ending"))yield return step;
  Check(GameObject.Find("Ending Bedroom")&&g.state.ended,"Continue restores the bedroom for completed saves");
  Button(g,"Replay");
  foreach(var step in Until(()=>g.ui.heading.text=="The Missing Researcher","replay starts in the village"))yield return step;
  Check(!GameObject.Find("Ending Bedroom")&&!g.state.ended&&!g.EndingLocksInput,"Replay clears both the bedroom and completion state");
  Check(errors.Count==0,"No Unity runtime errors during suite");
 }
}
}
