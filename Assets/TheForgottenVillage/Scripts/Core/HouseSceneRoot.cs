using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
namespace ForgottenVillage {
public class HouseSceneRoot : MonoBehaviour {
 public int houseIndex;public Transform arrival;public Transform safetyGate;public GameObject[] copiedRoots;
 public Transform archiveChest;
 bool archiveOpened;
 internal void RevealArchive(){
  if(archiveOpened||!archiveChest)return;
  archiveOpened=true;
  var lid=archiveChest.Find("Chest_Traditional_Lid");
  if(lid)StartCoroutine(OpenLid(lid));
 }
 IEnumerator OpenLid(Transform lid){
  Quaternion closed=lid.localRotation;
  Quaternion opened=closed*Quaternion.Euler(-74,0,0);
  const float duration=.42f;
  for(float time=0;time<duration;time+=Time.unscaledDeltaTime){
   lid.localRotation=Quaternion.Slerp(closed,opened,Mathf.SmoothStep(0,1,time/duration));
   yield return null;
  }
  lid.localRotation=opened;
 }
 public void PrepareForUnload(){
  var alchemist=GetComponent<AlchemistDreamHouse>();if(alchemist)alchemist.LeaveHouse();
  var workshop=GetComponent<ActiveWorkshopHouse>();if(workshop&&workshop.run)workshop.run.Stop();
  foreach(var tennis in GetComponentsInChildren<ElderTennis>(true))if(tennis.Running)tennis.StopMatch();
 }
 void Awake(){ClearInactiveStartingSelections(gameObject.scene.GetRootGameObjects());}
 // XRI starting selections bypass target validation. Hidden props have not run
 // Awake yet, so their cached Rigidbody is null even if the component exists.
 public static void ClearInactiveStartingSelections(GameObject[] roots){
  foreach(var root in roots)
   foreach(var socket in root.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInteractor>(true)){
    var target=socket.startingSelectedInteractable;
    if(target&&!target.isActiveAndEnabled)socket.startingSelectedInteractable=null;
   }
 }
 public void Bind(VillageGame game){
  foreach(var root in gameObject.scene.GetRootGameObjects()){
   foreach(var action in root.GetComponentsInChildren<VillageAction>(true)){action.game=game;if(action.kind=="pickup"&&game.state.inventory.Contains(action.item))action.gameObject.SetActive(false);}
   foreach(var station in root.GetComponentsInChildren<EngineeringStation>(true))station.Bind(game);
   foreach(var socket in root.GetComponentsInChildren<WorkshopSocket>(true))socket.game=game;
   foreach(var interactor in root.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInteractor>(true))if(interactor.gameObject.activeInHierarchy)interactor.interactionManager=game.interactionManager;
   foreach(var teleport in root.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.BaseTeleportationInteractable>(true))teleport.teleportationProvider=game.player.xrRig.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationProvider>(true);
   foreach(var interactable in root.GetComponentsInChildren<XRBaseInteractable>(true))if(interactable.gameObject.activeInHierarchy)interactable.interactionManager=game.interactionManager;
  }
  foreach(var tennis in GetComponentsInChildren<ElderTennis>(true))tennis.Bind(game);
  var alchemist=GetComponent<AlchemistDreamHouse>();if(alchemist)alchemist.Bind(game);
  var clock=GetComponent<ClockRhythmHouse>();if(clock)clock.Bind(game);
  var grid=GetComponent<PowerGridHouse>();if(grid)grid.Bind(game);
  var workshop=GetComponent<ActiveWorkshopHouse>();if(workshop)workshop.Bind(game);
  game.gate=safetyGate;if(game.gate&&game.state.ended)game.gate.localRotation=Quaternion.Euler(0,0,80);
  if(archiveChest&&!archiveChest.GetComponent<VillageInteractable>()){
   var chest=archiveChest.gameObject;
   var target=chest.AddComponent<BoxCollider>();
   target.center=new Vector3(0,.24f,0);
   target.size=new Vector3(.86f,.48f,.46f);
   var xr=chest.AddComponent<XRSimpleInteractable>();
   xr.interactionManager=game.interactionManager;
   var interaction=chest.AddComponent<VillageInteractable>();
   interaction.prompt="Inspect the archive chest";
   interaction.action.AddListener(()=>{if(!game.EndingLocksInput)game.ui.OpenArchive();});
  }
 }
}
}

