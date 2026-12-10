using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
namespace ForgottenVillage {
public class VillagePlayer : MonoBehaviour {
 public GameObject xrRig; public Camera desktopCamera; public CharacterController body; public VillageGame game; public XROrigin origin; public bool forceDesktop; public float speed=2.5f; public bool IsVR{get;private set;}
 public bool ActivityLocksMovement,ActivityUsesPointer,ActivityConsumesJournalKey;
 public string ActivityPrompt="";
 float pitch,fall;MonoBehaviour[] locomotion;bool menuPressed;
 void Awake(){locomotion=xrRig.GetComponentsInChildren<MonoBehaviour>(true);IsVR=XRSettings.isDeviceActive&&!forceDesktop;xrRig.SetActive(IsVR);desktopCamera.gameObject.SetActive(!IsVR);body.enabled=!IsVR;
  var listener=View.GetComponent<AudioListener>();
  if(!listener)listener=View.gameObject.AddComponent<AudioListener>();
  foreach(var other in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
   if(other!=listener)other.enabled=false;
  listener.enabled=true;
 }
 public Camera View=>IsVR?origin.Camera:desktopCamera;
 public void Teleport(Vector3 p,float yaw){
  // A destination change starts a new spatial context; ordinary HMD tracking does not.
  if(game&&game.ui)game.ui.InvalidatePlacement();
  if(IsVR){
   RefreshLocomotion();
   ResetGravity();
   var controller=origin.GetComponent<CharacterController>();
   bool wasEnabled=controller&&controller.enabled;
   if(wasEnabled)controller.enabled=false;
   try{
    origin.transform.rotation=Quaternion.Euler(0,yaw,0);
    origin.MoveCameraToWorldLocation(p+Vector3.up*origin.CameraInOriginSpaceHeight);
    Physics.SyncTransforms();
   }finally{if(wasEnabled)controller.enabled=true;}
  }else{body.enabled=false;transform.position=p;transform.rotation=Quaternion.Euler(0,yaw,0);body.enabled=true;pitch=0;desktopCamera.transform.localRotation=Quaternion.identity;fall=0;}}
 public void PlaceEndingView(Vector3 eye,float yaw,float desktopPitch){
  if(game.ui)game.ui.InvalidatePlacement();
  if(IsVR){
   ResetGravity();
   var controller=origin.GetComponent<CharacterController>();
   bool enabled=controller&&controller.enabled;
   if(enabled)controller.enabled=false;
   try{
    origin.MatchOriginUpCameraForward(Vector3.up,Quaternion.Euler(0,yaw,0)*Vector3.forward);
    origin.MoveCameraToWorldLocation(eye);
   }finally{if(enabled)controller.enabled=true;}
  }else{
   Teleport(eye,yaw);
   transform.position+=eye-desktopCamera.transform.position;
   desktopCamera.transform.localRotation=Quaternion.Euler(desktopPitch,0,0);
  }
  Physics.SyncTransforms();
 }
 void ResetGravity(){
  foreach(var behaviour in locomotion)
   if(behaviour is GravityProvider gravity){
    gravity.ResetFallForce();
    // XRI may already have queued this movement object for the current frame.
    gravity.transformation.motion=Vector3.zero;
   }
 }
 public void RefreshLocomotion(){
  if(!IsVR)return;
  bool allow=!ActivityLocksMovement&&game.playing&&!game.EndingLocksInput&&!game.ui.IsOpen&&!(game.transitions&&game.transitions.Busy);if(!allow)ResetGravity();foreach(var b in locomotion)if(b&&(b.GetType().Name.Contains("MoveProvider")||b.GetType().Name.Contains("SnapTurnProvider")||b.GetType().Name.Contains("TeleportationProvider")||b is GravityProvider))b.enabled=allow;
 }
 void Update(){if(game.EndingLocksInput){RefreshLocomotion();if(!IsVR){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}return;}if(IsVR){RefreshLocomotion();var device=InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.menuButton,out bool pressed);if(pressed&&!menuPressed){if(game.ui.IsOpen)game.ui.Close();else game.ui.Pause();}menuPressed=pressed;}var k=Keyboard.current;var m=Mouse.current;if(k!=null&&k.escapeKey.wasPressedThisFrame){if(game.ui.IsOpen)game.ui.Close();else game.ui.Pause();}if(k!=null&&!ActivityConsumesJournalKey&&k.jKey.wasPressedThisFrame)game.ui.Journal();if(k!=null&&k.iKey.wasPressedThisFrame)game.ui.Inventory();if(IsVR||k==null||m==null)return;bool move=game.playing&&!game.ui.IsOpen&&!(game.transitions&&game.transitions.Busy);Cursor.lockState=move&&!ActivityUsesPointer?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!move||ActivityUsesPointer;if(!move)return;if(ActivityLocksMovement){game.ui.Prompt(ActivityPrompt);return;}var d=m.delta.ReadValue()*.09f;transform.Rotate(0,d.x,0);pitch=Mathf.Clamp(pitch-d.y,-80,80);desktopCamera.transform.localRotation=Quaternion.Euler(pitch,0,0);Vector3 v=new Vector3((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),0,(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));fall=body.isGrounded?-1:fall-9.81f*Time.deltaTime;body.Move((transform.TransformDirection(v.normalized)*speed+Vector3.up*fall)*Time.deltaTime);if(transform.position.y< -30)Teleport(game.villageSpawn.position,0);if(Physics.Raycast(View.transform.position,View.transform.forward,out var hit,4)){var target=hit.collider.GetComponentInParent<VillageInteractable>();game.ui.Prompt(target?target.prompt:"");if(target&&k.eKey.wasPressedThisFrame)target.Activate();}else game.ui.Prompt("");}
}
}



