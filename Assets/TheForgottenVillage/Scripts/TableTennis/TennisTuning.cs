using UnityEngine;
namespace ForgottenVillage {
[CreateAssetMenu(menuName="Forgotten Village/Table tennis tuning")]
public class TennisTuning : ScriptableObject {
 [Header("Ball and normal hits")]
 [Range(3,12)] public float maximumBallSpeed=9;
 [Range(0,1)] public float aimAssist=.75f;
 public float minimumSwingSpeed=.25f, contactCooldown=.12f, rallyTimeout=15;
 [Header("Grip smash: every condition must pass")]
 public float smashMinimumHeight=1.08f, smashMaximumHeight=2.1f;
 public float smashMinimumSwingSpeed=1.5f, smashMinimumForwardSpeed=.6f;
 public float smashMaximumRisingSpeed=.6f, smashMinimumFaceAlignment=.35f;
 [Header("Elder shots (metres and metres/second)")]
 [Tooltip("Ball centre height above the activity origin; tabletop is 0.76 m high.")]
 [Range(.82f,1.2f)] public float elderServeHeight=.98f;
 [Tooltip("Minimum height above the straight start-to-target line at mid-flight. Smaller = flatter.")]
 [Range(0,.4f)] public float elderServeArcHeight=.18f;
 [Tooltip("Preferred horizontal speed. Arc and net clearance can require a longer flight.")]
 [Range(2,7)] public float elderServeSpeed=5.5f;
 [Tooltip("Minimum height above the straight start-to-target line at mid-flight. Smaller = flatter.")]
 [Range(0,.4f)] public float elderReturnArcHeight=.2f;
 [Tooltip("Preferred horizontal speed. Arc and net clearance can require a longer flight.")]
 [Range(2,7)] public float elderReturnSpeed=5f;
 [Tooltip("Minimum gap between the ball bottom and net top, including both edges of the net.")]
 [Range(.01f,.2f)] public float netClearance=.04f;
 [Header("Elder movement")]
 public float elderSpeed=2.8f, elderReactionTime=.12f;
 [Range(0,.25f)] public float elderError=.045f;
}
public static class TennisShots {
 public static bool IsSmash(TennisTuning t,Vector3 ball,Vector3 incoming,Vector3 swing,Vector3 normal){
  return ball.z<-.05f&&ball.z>-2.2f&&Mathf.Abs(ball.x)<1.05f&&ball.y>=t.smashMinimumHeight&&ball.y<=t.smashMaximumHeight
   &&incoming.z<0&&incoming.y<=t.smashMaximumRisingSpeed&&swing.magnitude>=t.smashMinimumSwingSpeed
   &&swing.z>=t.smashMinimumForwardSpeed&&Mathf.Abs(normal.z)>=t.smashMinimumFaceAlignment;
 }
 public static Vector3 ToTarget(Vector3 from,Vector3 target,float duration){return (target-from)/duration-Physics.gravity*(duration*.5f);}
 // Keep one gravity-based trajectory solver for every shot. These dimensions match ElderTennisBuilder.
 public static Vector3 ElderShot(TennisTuning t,Vector3 at,bool serve){
  var target=new Vector3(serve?0:Mathf.Clamp(at.x*.25f,-.3f,.3f),.79f,-.85f);
  float arc=Mathf.Max(0,serve?t.elderServeArcHeight:t.elderReturnArcHeight);
  float speed=Mathf.Max(.1f,serve?t.elderServeSpeed:t.elderReturnSpeed);
  float gravity=Mathf.Max(.001f,-Physics.gravity.y);
  var horizontal=target-at;horizontal.y=0;
  // At half the flight time, gravity adds g*T*T/8 above the straight chord.
  float duration=Mathf.Max(horizontal.magnitude/speed,Mathf.Sqrt(8*arc/gravity));
  float netHeight=.9125f+TennisBall.Radius+Mathf.Max(0,t.netClearance);
  float netEdge=.0125f+TennisBall.Radius;
  duration=Mathf.Max(duration,NetFlightTime(at,target,netEdge,netHeight,gravity));
  duration=Mathf.Max(duration,NetFlightTime(at,target,-netEdge,netHeight,gravity));
  return ToTarget(at,target,Mathf.Max(.01f,duration));
 }
 static float NetFlightTime(Vector3 at,Vector3 target,float z,float height,float gravity){
  float fraction=(z-at.z)/(target.z-at.z);
  if(fraction<=0||fraction>=1)return 0;
  // y(u) = lerp(start,target,u) + g*T*T*u*(1-u)/2.
  float lift=Mathf.Max(0,height-Mathf.Lerp(at.y,target.y,fraction));
  return Mathf.Sqrt(2*lift/(gravity*fraction*(1-fraction)));
 }
 public static Vector3 PlayerReturn(TennisTuning t,Vector3 at,Vector3 incoming,Vector3 swing,Vector3 normal,bool smash){
  if(Vector3.Dot(normal,swing-incoming)<0)normal=-normal;
  var reflected=incoming+normal*(2*Mathf.Max(.3f,Vector3.Dot(swing-incoming,normal)));
  float side=Mathf.Clamp(swing.x*.18f+normal.x*.35f,-.55f,.55f);
  float duration=smash?.45f:Mathf.Clamp(.8f-swing.magnitude*.035f,.5f,.78f);
  var assisted=ToTarget(at,new Vector3(side,.79f,.85f),duration);
  // A correctly timed smash receives a directed attacking impulse; normal returns retain configurable assistance.
  return Vector3.ClampMagnitude(smash?assisted:Vector3.Lerp(reflected,assisted,t.aimAssist),t.maximumBallSpeed);
 }
}
}
