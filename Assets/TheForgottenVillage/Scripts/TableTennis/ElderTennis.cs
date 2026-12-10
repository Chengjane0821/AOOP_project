using UnityEngine;
using UnityEngine.XR;
using TMPro;
namespace ForgottenVillage {
public class ElderTennis : MonoBehaviour {
 public VillageGame game; public TennisTuning tuning;public TennisBall ball;
 public TennisPaddle playerPaddle,elderPaddle;public Transform playerStanding,npcStanding;
 public TextMeshPro scoreboard,instructions,feedback;public GameObject photograph;
 public TennisRules rules=new TennisRules();public bool Running {get;private set;}
 public bool RallyActive=>Running&&!paused&&rules.phase==TennisRules.Phase.Rally;
 public bool PlayerTurn=>lastPlayer==false;
 bool lastPlayer,landed,paused;int bounces;float timer,rallyTime,feedbackTime;Vector3 pausedVelocity,pausedSpin;
 public void Bind(VillageGame value){game=value;playerPaddle.match=this;elderPaddle.match=this;ball.match=this;RefreshEvidence();ball.Park(transform.TransformPoint(new Vector3(0,1.2f,0)));RefreshScore();}
 public void Offer(){if(!game)return;if(Running){game.ui.Show("Table tennis","Continue your match or start again with a fresh score.");game.ui.Button("Resume",game.ui.Close);game.ui.Button("Restart match",StartMatch);game.ui.Button("Leave table",StopMatch);return;}
  if(game.state.elderTennisWon&&!game.state.elderMemoryRecovered){Memory();return;}
  game.ui.Show("Village Elder",game.state.elderTennisWon?"I remember our missing friend. Please inspect the scratched photograph. We can also play another match.":"Ah... a visitor? I can barely remember anything anymore.\nSomething happened last night, but my memories are confused.\nI used to love table tennis. Maybe a match will bring something back.\nReturn ten shots in three chances, and perhaps I'll remember our missing villager.");
  game.ui.Button("Let's play!",StartMatch);game.ui.Button("Maybe later",game.ui.Close);
  game.ui.Button(playerPaddle.hand==XRNode.RightHand?"Use left hand":"Use right hand",()=>{playerPaddle.hand=playerPaddle.hand==XRNode.RightHand?XRNode.LeftHand:XRNode.RightHand;Offer();});
 }
 public void StartMatch(){if(!game||!game.playing||game.house!=0)return;rules.BeginMatch();Running=true;game.player.ActivityLocksMovement=true;paused=false;timer=3;rallyTime=0;
  game.player.Teleport(playerStanding.position,playerStanding.eulerAngles.y);playerPaddle.gameObject.SetActive(true);playerPaddle.ResetTracking();elderPaddle.ResetTracking();
  ball.Park(transform.TransformPoint(new Vector3(0,tuning.elderServeHeight,1.15f)));game.ui.Close();Feedback("GET READY",3);RefreshScore();
 }
 public void StopMatch(){Running=false;if(game)game.player.ActivityLocksMovement=false;paused=false;rules.phase=TennisRules.Phase.Idle;ball.Park(transform.TransformPoint(new Vector3(0,1.2f,0)));playerPaddle.gameObject.SetActive(false);if(game)game.ui.Close();RefreshScore();}
 void Update(){if(!game)return;if(feedbackTime>0){feedbackTime-=Time.unscaledDeltaTime;if(feedbackTime<=0&&feedback)feedback.text="";}
  if(!Running)return;
  bool shouldPause=game.ui.IsOpen||!game.playing||(game.player.IsVR&&!playerPaddle.TrackingValid);
  if(shouldPause!=paused){paused=shouldPause;if(paused){pausedVelocity=ball.Body.linearVelocity;pausedSpin=ball.Body.angularVelocity;ball.Body.isKinematic=true;}else if(rules.phase==TennisRules.Phase.Rally){ball.Body.isKinematic=false;ball.Body.linearVelocity=pausedVelocity;ball.Body.angularVelocity=pausedSpin;playerPaddle.ResetTracking();}}
  if(paused){if(scoreboard)scoreboard.text="PAUSED\nClose the menu / restore controller tracking";return;}
  timer-=Time.deltaTime;
  if(rules.phase==TennisRules.Phase.Countdown&&timer<=0)Serve();
  else if(rules.phase==TennisRules.Phase.Rally){rallyTime+=Time.deltaTime;if(rallyTime>tuning.rallyTimeout)BallOut();}
  RefreshScore();
 }
 void Serve(){rules.BeginRally();lastPlayer=false;landed=false;bounces=0;rallyTime=0;
  var at=new Vector3(0,tuning.elderServeHeight,1.15f);var velocity=TennisShots.ElderShot(tuning,at,true);
  ball.Serve(transform.TransformPoint(at),transform.TransformDirection(velocity));Feedback("PLAY",1);
 }
 public bool PaddleContact(TennisPaddle paddle,Vector3 worldPosition,Vector3 worldIncoming){if(!RallyActive)return false;
  bool player=paddle.player;
  // A return is allowed only after one bounce on the receiver's half.
  if(player==lastPlayer)return false;
  var at=transform.InverseTransformPoint(worldPosition);var incoming=transform.InverseTransformDirection(worldIncoming);
  var swing=transform.InverseTransformDirection(paddle.VelocityAt(worldPosition));var normal=transform.InverseTransformDirection(paddle.transform.forward);
  if(player&&swing.magnitude<tuning.minimumSwingSpeed)return false;
  if(!landed||bounces!=1)return false;
  if(player&&at.z>=0)return false;
  if(!player&&at.z<=0)return false;
  Vector3 outgoing=player?TennisShots.PlayerReturn(tuning,at,incoming,swing,normal):TennisShots.ElderShot(tuning,at,false);
  if(feel)feel.Hit(player);
  if(player)rules.PlayerHit();
  if(rules.phase==TennisRules.Phase.Won){FinishChallenge();return true;}
  lastPlayer=player;landed=false;bounces=0;rallyTime=0;
  ball.Strike(transform.TransformDirection(Vector3.ClampMagnitude(outgoing,tuning.maximumBallSpeed)));
  if(player){Feedback("Nice Hit!",1.4f);game.audioFeedback?.Play(game.audioFeedback.positive,.45f);}
  return true;
 }
 public TennisFeedback feel;
 public void TableBounce(Vector3 position){if(!RallyActive)return;bool onPlayerSide=transform.InverseTransformPoint(position).z<0;
  bool receiverSide=onPlayerSide!=lastPlayer;
  if(!receiverSide){EndRally(!lastPlayer);return;}landed=true;bounces++;
  if(feel)feel.Bounce();if(bounces>=2)EndRally(lastPlayer);
 }
 public void NetFault(){if(RallyActive){Feedback("NET",1);EndRally(!lastPlayer);}}
 public void BallOut(){if(RallyActive)EndRally(landed?lastPlayer:!lastPlayer);}
 void EndRally(bool playerWon){if(!RallyActive)return;rules.EndRally(!playerWon);ball.Park(ball.Body.position);timer=3;
  if(rules.phase==TennisRules.Phase.Lost)FinishChallenge();
  else {
   if(!playerWon)game.audioFeedback?.Play(game.audioFeedback.negative,.7f);
   Feedback(playerWon?"Elder missed!":"Miss!",3);
  }
  RefreshScore();
 }
 void FinishChallenge(){
  Running=false;game.player.ActivityLocksMovement=false;playerPaddle.gameObject.SetActive(false);
  ball.Park(ball.Body.position);
  if(rules.phase==TennisRules.Phase.Won){
   game.audioFeedback?.Success();
   Feedback("Challenge Complete!",3);game.state.elderTennisWon=true;game.state.puzzleSolved[0]=true;game.Commit();Memory();
  }else{
   game.audioFeedback?.Play(game.audioFeedback.negative);
   Feedback("Challenge Failed — Try Again",3);game.ui.Show("Challenge Failed — Try Again","Return ten shots across three chances.");game.ui.Button("Retry match",StartMatch);game.ui.Button("Maybe later",game.ui.Close);
  }
  RefreshScore();
 }
 public void Memory(){if(!game||!game.state.elderTennisWon)return;game.ui.Show("Challenge Complete! — Wait... I remember!","There was another person living here. We used to play table tennis together.\nThey kept asking about memories and strange experiments.\nI remember an old photograph... someone's face was scratched out.\nPlease take a look. Perhaps it will help you discover what happened.");game.ui.Button("Look at the photograph",()=>{game.state.elderMemoryRecovered=true;game.Commit();RefreshEvidence();game.ui.Close();game.ui.Toast("Inspect the photograph beside the table, then show a keyboard to the camera.");});}
 public void RefreshEvidence(){if(photograph&&game)photograph.SetActive(game.state.elderTennisWon&&game.state.elderMemoryRecovered);}
 static TMP_FontAsset scoreFont;
 bool localizedScore;
 void Start(){
  if(!scoreboard)return;
  foreach(var family in new[]{"Noto Sans CJK TC","Microsoft JhengHei","Noto Sans CJK SC"}){
   if(!scoreFont)scoreFont=TMP_FontAsset.CreateFontAsset(family,"Regular");
   if(!scoreFont)continue;
   scoreboard.font=scoreFont;localizedScore=true;break;
  }
  RefreshScore();
 }
 void RefreshScore(){
  if(scoreboard)scoreboard.text=$"ELDER'S TABLE TENNIS\n{(localizedScore?"成功擊球：":"Successful hits: ")}{rules.hits} / {TennisRules.Goal}\n{(localizedScore?"剩餘機會：":"Chances left: ")}{rules.remaining} / {TennisRules.Chances}";
 }
 public void Feedback(string text,float seconds){if(feedback)feedback.text=text;feedbackTime=seconds;}
 void OnDisable(){Running=false;if(game&&game.player)game.player.ActivityLocksMovement=false;if(playerPaddle)playerPaddle.gameObject.SetActive(false);}
}
}
