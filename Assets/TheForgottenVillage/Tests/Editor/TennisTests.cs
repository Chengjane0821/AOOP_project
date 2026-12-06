using NUnit.Framework;
using UnityEngine;
namespace ForgottenVillage.Tests {
public class TennisTests {
 [Test] public void ThreeFourThreeWinsImmediately(){
  var r=new TennisRules();r.BeginMatch();
  foreach(int count in new[]{3,4,3}){
   r.BeginRally();for(int i=0;i<count;i++)r.PlayerHit();r.EndRally(true);
  }
  Assert.AreEqual(TennisRules.Phase.Won,r.phase);Assert.AreEqual(10,r.hits);Assert.AreEqual(1,r.remaining);
 }
 [Test] public void ThreeMissesAllowFreshRetry(){
  var r=new TennisRules();r.BeginMatch();
  for(int i=0;i<3;i++){r.BeginRally();r.PlayerHit();r.EndRally(true);r.EndRally(true);}
  Assert.AreEqual(TennisRules.Phase.Lost,r.phase);Assert.AreEqual(3,r.hits);
  r.BeginMatch();Assert.AreEqual(0,r.hits);Assert.AreEqual(3,r.remaining);
 }
 [Test] public void ShotSpeedCannotExceedConfiguredCap(){var t=ScriptableObject.CreateInstance<TennisTuning>();var shot=TennisShots.PlayerReturn(t,new Vector3(0,1.5f,-1),Vector3.back*20,Vector3.forward*100,Vector3.forward,true);Assert.LessOrEqual(shot.magnitude,t.maximumBallSpeed+.001f);Object.DestroyImmediate(t);}
 [TestCase(-1.2f,1.1f)] [TestCase(-2.1f,1.6f)] [TestCase(-.4f,2f)]
 public void ValidSmashClearsNetAndLandsOnOpponentTable(float z,float y){var t=ScriptableObject.CreateInstance<TennisTuning>();var at=new Vector3(0,y,z);var velocity=TennisShots.PlayerReturn(t,at,new Vector3(0,-1,-3),new Vector3(0,0,2),Vector3.forward,true);float netTime=-z/velocity.z;var net=at+velocity*netTime+Physics.gravity*(netTime*netTime*.5f);Assert.Greater(net.y,.9325f);var landing=at+velocity*.45f+Physics.gravity*(.45f*.45f*.5f);Assert.That(landing.z,Is.InRange(.1f,1.37f));Assert.That(landing.y,Is.EqualTo(.79f).Within(.001f));Object.DestroyImmediate(t);}
 [TestCase(true,0,.98f,1.15f)]
 [TestCase(false,-.85f,.82f,1.48f)]
 [TestCase(false,0,1.05f,1.48f)]
 [TestCase(false,.85f,1.8f,1.48f)]
 public void ElderShotClearsWholeNetAndLandsInsidePlayerHalf(bool serve,float x,float y,float z){
  var t=ScriptableObject.CreateInstance<TennisTuning>();
  try {
   var at=new Vector3(x,y,z);var velocity=TennisShots.ElderShot(t,at,serve);
   Assert.Less(velocity.magnitude,t.maximumBallSpeed);
   foreach(float edge in new[]{-.0325f,0,.0325f}){
    float time=(edge-z)/velocity.z;var crossing=at+velocity*time+Physics.gravity*(time*time*.5f);
    Assert.GreaterOrEqual(crossing.y,.9125f+TennisBall.Radius+t.netClearance-.0001f);
   }
   float landingTime=(-.85f-z)/velocity.z;var landing=at+velocity*landingTime+Physics.gravity*(landingTime*landingTime*.5f);
   Assert.That(landing.y,Is.EqualTo(.79f).Within(.0001f));
   Assert.That(landing.x,Is.InRange(-.3f,.3f));Assert.That(landing.z,Is.InRange(-1.35f,-.02f));
   var old=TennisShots.ToTarget(at,new Vector3(landing.x,.79f,-.85f),serve?.85f:.82f);
   Assert.Less(velocity.y,old.y);Assert.Greater(Mathf.Abs(velocity.z),Mathf.Abs(old.z));
  } finally {Object.DestroyImmediate(t);}
 }
 [Test] public void FlatFastServeStillRespectsNetClearance(){
  var t=ScriptableObject.CreateInstance<TennisTuning>();
  try {
   t.elderServeHeight=.82f;t.elderServeArcHeight=0;t.elderServeSpeed=7;
   var at=new Vector3(0,t.elderServeHeight,1.15f);
   foreach(float clearance in new[]{.01f,.04f,.2f}){
    t.netClearance=clearance;var velocity=TennisShots.ElderShot(t,at,true);
    foreach(float edge in new[]{-.0325f,.0325f}){
     float time=(edge-at.z)/velocity.z;float y=at.y+velocity.y*time+Physics.gravity.y*time*time*.5f;
     Assert.GreaterOrEqual(y,.9125f+TennisBall.Radius+clearance-.0001f);
    }
   }
  } finally {Object.DestroyImmediate(t);}
 }
 [Test] public void ElderClueRequiresWinMemoryAndInspection(){var s=new VillageSave{elder=true};s.puzzleSolved[0]=true;Assert.IsFalse(s.CanClaim(0));s.elderTennisWon=true;Assert.IsFalse(s.CanClaim(0));s.elderMemoryRecovered=true;Assert.IsFalse(s.CanClaim(0));s.photograph=true;Assert.IsFalse(s.CanClaim(0));s.objects[0]=RecognitionIntegrationTests.Evidence(0).ToEvidence();Assert.IsTrue(s.CanClaim(0));Assert.IsFalse(s.Unlocked);s.clues[0]=true;Assert.IsFalse(s.Unlocked);}
 [Test] public void CompletedLegacyClueMigratesButUnfinishedDividerDoesNot(){var s=new VillageSave{version=2,elder=true};s.puzzleSolved[0]=true;s.Normalize();Assert.IsFalse(s.elderTennisWon);Assert.IsFalse(s.puzzleSolved[0]);s=new VillageSave{version=2,elder=true};s.clues[0]=true;s.Normalize();Assert.IsTrue(s.elderTennisWon&&s.elderMemoryRecovered&&s.photograph&&!s.CanClaim(0));}
 [Test] public void PhysicalChestNeedsRecoveredMemoriesAndThreeLiveObjectRecords(){var s=new VillageSave{elder=true,elderTennisWon=true,elderMemoryRecovered=true,photograph=true,alchemistDreamWon=true,alchemistMemoryRecovered=true,alchemistEvidenceInspected=true,clockRhythmWon=true,clockMemoryRecovered=true,technicianGridWon=true,technicianMemoryRecovered=true,carpenterBridgeWon=true,carpenterArcadeWon=true,carpenterMemoryRecovered=true,faultyTest=true,fixedTest=true};for(int i=0;i<5;i++)s.clues[i]=s.puzzleSolved[i]=true;for(int i=0;i<4;i++)s.evidence[i]=true;
  for(int i=0;i<5;i++){string id=System.Guid.NewGuid().ToString("N");s.objects[i]=new ObjectEvidence{requestId=id,objectName=ObjectQuests.Categories[i],snapshot=id+".jpg",capturedUtc=System.DateTimeOffset.UtcNow.ToString("O"),confidence=.99f,frames=3};}
  Assert.IsTrue(s.PhysicalChestAuthorized);s.objects[2].simulated=true;s.objects[2].snapshot="";Assert.IsFalse(s.Authorized);Assert.IsFalse(s.PhysicalChestAuthorized);s.clues[0]=false;Assert.IsFalse(s.Unlocked);
 }
 [Test] public void SaveRoundTripPreservesElderEvidence(){var s=new VillageSave{elder=true,elderTennisWon=true,elderMemoryRecovered=true,photograph=true};s.puzzleSolved[0]=s.clues[0]=true;s.objects[0]=RecognitionIntegrationTests.Evidence(0).ToEvidence();var loaded=JsonUtility.FromJson<VillageSave>(JsonUtility.ToJson(s));loaded.Normalize();Assert.IsTrue(loaded.clues[0]);Assert.IsFalse(loaded.Unlocked);}
}
}
