using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace ForgottenVillage {
public static class VillageStorage {
 public static bool Simulation; public static string overridePath; public static string PathName=>overridePath??Path.Combine(Application.persistentDataPath,Simulation?"forgotten-village-mock-v1.json":"forgotten-village-v1.json");
 public static void Save(VillageSave s){
  if(EndingDemoLauncher.Active)return;
  string path=PathName,tmp=path+".tmp";File.WriteAllText(tmp,JsonUtility.ToJson(s,true));
  for(int attempt=0;;attempt++){
   try{if(File.Exists(path))File.Replace(tmp,path,path+".bak");else File.Move(tmp,path);return;}
   catch(IOException e){
    // Windows scanners/readers can briefly deny deletion during atomic replacement.
    // Keep the old save and completed temp file; never fall back to truncating either.
    int code=e.HResult&0xffff;
    if(attempt>=3 || (code!=32&&code!=33&&code!=1175) || !File.Exists(tmp))throw;
    System.Threading.Thread.Sleep(15*(attempt+1));
   }
  }
 }
 public static VillageSave Load(){if(EndingDemoLauncher.Active)return EndingDemoLauncher.CreateProgress();foreach(var p in new[]{PathName,PathName+".bak"}){try{if(File.Exists(p)){var s=JsonUtility.FromJson<VillageSave>(File.ReadAllText(p));if(s!=null&&s.version>=1&&s.version<=VillageSave.CurrentVersion){s.Normalize();if(s.simulation==Simulation)return s;}}}catch(Exception e){Debug.LogWarning("Save recovery: "+e.Message);}}return new VillageSave { simulation=Simulation };}
}
public class VillageGame : MonoBehaviour {
 public HouseTransitions transitions;public UnityEngine.XR.Interaction.Toolkit.XRInteractionManager interactionManager; public VillageAudio audioFeedback; public VillagePlayer player; public VillageUI ui; public HardwareConsole hardware; public Transform villageSpawn; public Transform[] interiors, entrances; public Transform gate;
 public VillageSave state=new VillageSave(); public bool playing; public int house=-1;
 public ObjectRecognitionClient recognition;
 public GameObject endingBedroom;
 VillageEnding ending;
 bool changingRun;
 public bool EndingLocksInput=>changingRun||(ending&&ending.LocksInput);
 bool CanChangeRun=>!changingRun&&!(ending&&ending.IsPlaying)&&!(transitions&&transitions.Busy);
 public event Action<int> ClueCollected;
 void Awake(){if(!recognition)recognition=GetComponent<ObjectRecognitionClient>();if(!recognition)recognition=gameObject.AddComponent<ObjectRecognitionClient>();recognition.game=this;state.Normalize();}
 public static readonly string[] Houses={"Elder's House","Alchemist's House","Carpenter's House","Technician's House","Clockmaker's House","Abandoned House"};
 public static readonly string[] Clues={"The Forgotten Person / Scratched Photograph","Memory Signal Filtering Record","Analog Front-End Records","Safety Controller Software Record","Timing Analysis Record"};
 public static readonly string[] Notes={"A table tennis match restored the Elder's memory of a missing friend who investigated memories and strange experiments. The scratched photograph hides a sixth villager.","The Alchemist's endless airplane dream was a recurring memory experiment. After reaching the horizon, she recovered a record linking the dream to the Memory Interface Controller.","The analog front end uses an inverting common-source stage. The small-signal gain depends on transconductance and the parallel drain load.","Deployed pass-by-value code slices the derived safety controller. The unsafe test logs RUN; the reference fix correctly returns STOP.","The original path has negative setup slack. This is a potential timing violation, not proof that it caused the incident."};
 void Start(){player.Teleport(villageSpawn.position, villageSpawn.eulerAngles.y);if(EndingDemoLauncher.Active)NewGame();else ui.Menu();}
 public void NewGame(){if(!CanChangeRun)return;recognition.Cancel();state=EndingDemoLauncher.Active?EndingDemoLauncher.CreateProgress():new VillageSave { simulation=recognition.simulation };if(gate)gate.localRotation=Quaternion.identity;hardware.ResetSession();foreach(var a in FindObjectsByType<VillageAction>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(a.kind=="pickup")a.gameObject.SetActive(true);foreach(var station in FindObjectsByType<EngineeringStation>(FindObjectsSortMode.None))station.ResetValues();Commit();Begin();}
 public void Continue(){if(EndingDemoLauncher.Active){NewGame();return;}if(!CanChangeRun)return;recognition.Cancel();state=VillageStorage.Load();hardware.ResetSession();Begin();}
 void Begin(){changingRun=true;playing=true;StartCoroutine(BeginAfterReturn());}
 System.Collections.IEnumerator BeginAfterReturn(){
  // Keep the synchronous startup path used by the title screen and scene fixtures.
  if(ending&&ending.LocksInput)yield return ending.Clear();
  if(transitions){transitions.ReturnToStart();while(transitions.Busy)yield return null;}
  else {player.Teleport(villageSpawn.position,villageSpawn.eulerAngles.y);audioFeedback?.SetRoom(-1);}
  house=-1;ui.RefreshTracker();
  changingRun=false;
  if(EndingDemoLauncher.Active){Enter(5);yield break;}
  if(state.ended){PlayEnding(true);yield break;}
  ui.Message("The Missing Researcher",state.elder?"Your investigation is restored. Complete each house challenge, verify its physical object at the camera, and collect all five clues.":"You arrive at a quiet village surrounded by mountains. Something feels wrong.\n\nSpeak to the Village Elder beside the amber sign.");
 }
 public void Commit(){try{VillageStorage.Save(state);}catch(Exception e){Debug.LogError(e);ui.Toast("Save failed: "+e.Message);}ui.RefreshTracker();}
 public bool Award(int id){if(!state.CanClaim(id)){ui.Toast("Complete this house's challenge and evidence requirements first.");return false;}if(state.clues[id])return true;state.clues[id]=true;if(!state.inventory.Contains(Clues[id]))state.inventory.Add(Clues[id]);Commit();ClueCollected?.Invoke(id);if(audioFeedback)audioFeedback.Play(audioFeedback.clue);ui.Toast("Record recovered: "+Clues[id]+(state.Unlocked?" - Abandoned House unlocked":""));return true;}
 public void CompletePuzzle(int id){if(id==2)ui.Toast("Complete the Carpenter's Quick Hands challenge first.");}
 public void Enter(int id){if(EndingLocksInput||!playing||id<0||id>=6)return;if(!state.elder){ui.Toast("Meet the Village Elder before investigating.");return;}if(id==5&&!state.Unlocked){ui.Toast("Locked: complete all five house challenges and collect their clues.");return;}if(transitions){transitions.Enter(id);return;}house=id;player.Teleport(interiors[id].position,interiors[id].eulerAngles.y);ui.Close();ui.Toast(Houses[id]);}
 public void Exit(){if(EndingLocksInput||house<0)return;if(transitions){transitions.Exit();return;}player.Teleport(entrances[house].position,entrances[house].eulerAngles.y);house=-1;ui.Close();Commit();}
 public void PickUp(string id,string description){if(!state.inventory.Contains(id)){state.inventory.Add(id);Commit();}ui.Message(id,description);}
 public void InspectPhoto(){if(house!=0||!state.elderTennisWon||!state.elderMemoryRecovered){ui.Toast("Win the Elder's match and hear his recovered memory first.");return;}state.photograph=true;if(!state.inventory.Contains("Scratched photograph"))state.inventory.Add("Scratched photograph");Commit();ui.InvestigateObject(0);}
 public void Review(int i,Action back=null){if(!state.Unlocked)return;string[] text={"The photograph links the missing villager to the Memory Interface Controller. The Alchemist's dream record identifies a recurring memory experiment. Three technical records describe its analog front end, software safety decisions and timing. The deployed revision is MIC-17.","Deployed MIC-17 uses evaluate(Controller c). Runtime log: unsafe=true; evaluate=RUN; gate enabled. Reproducing that exact implementation confirms object slicing.","Timing report: T=10 ns, setup=1 ns, uncertainty=0.5 ns, clock-to-Q=1 ns, combinational=9 ns. Slack=-1.5 ns. No incident waveform exists: timing remains an additional risk.","Unsafe sequence: unsafe sensor asserted -> derived controller copied into base value -> RUN logged -> experiment enabled. A signed letter inside the archive chest may identify the researcher."};audioFeedback?.Play(audioFeedback.labReader,.8f);state.evidence[i]=true;Commit();ui.Show("Laboratory evidence "+(i+1),text[i]);ui.Button("Continue",back??new Action(ui.Close));}
 public bool Finish(){
  if(EndingLocksInput)return true;
  if(!state.Authorized){ui.Toast("Review all four laboratory records and reproduce both controller diagnostics first.");return false;}
  if(!VillageEnding.HasBedroom(endingBedroom)){ui.Toast("The ending bedroom is missing from this scene.");return false;}
  hardware.RequestGate(state);
  if(gate)gate.localRotation=Quaternion.Euler(0,0,80);
  if(transitions&&transitions.Current)transitions.Current.RevealArchive();
  ui.LetterPage("If I forget, follow the five records back here.\n\nI built the Memory Interface Controller. That night it kept running after the unsafe signal. By morning, no one remembered me. I didn't remember myself.",1);
  ui.Button("Turn the page",ReadLetterSignature);
  return true;
 }
 void ReadLetterSignature(){
  ui.LetterPage("Look at the student ID tucked beneath this page. The wristband in the photograph is mine.\n\nI am the missing researcher.\n\nIf you've made it this far, you've found your way back.",2);
  ui.Button("Lower the letter",()=>{
   if(audioFeedback)audioFeedback.Play(audioFeedback.ending);
   PlayEnding(false);
  });
 }
 void PlayEnding(bool resume){
  if(!ending)ending=gameObject.AddComponent<VillageEnding>();
  ending.Play(this,resume);
 }
 internal void MarkEndingComplete(){if(state.ended)return;state.ended=true;Commit();}
 public void ReturnFromEnding(){
  if(!CanChangeRun)return;
  changingRun=true;
  ui.Show("Returning to the village","");
  StartCoroutine(ReturnFromEndingRoutine());
 }
 System.Collections.IEnumerator ReturnFromEndingRoutine(){
  if(ending&&ending.LocksInput)yield return ending.Clear();
  if(transitions){transitions.ReturnToStart();while(transitions.Busy)yield return null;}
  else {player.Teleport(villageSpawn.position,villageSpawn.eulerAngles.y);audioFeedback?.SetRoom(-1);}
  house=-1;
  changingRun=false;
  ui.Menu();
 }
 public string Objective=>!state.elder?"Meet the Village Elder":!state.Unlocked?"Challenges "+state.puzzleSolved.Count(x=>x)+"/5 | Objects "+Enumerable.Range(0,5).Count(state.ObjectVerified)+"/5 | Clues "+state.clues.Count(x=>x)+"/5":!state.Authorized?"Enter the Abandoned House and review the laboratory records":!state.ended?"Release the archive chest latch":"The truth is remembered";
}
}




