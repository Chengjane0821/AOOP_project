using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.InputSystem.XR;

namespace ForgottenVillage.Tests {
    public class DialoguePositionTests {
        const string Report = "Verification/dialogue-position-playmode.txt";
        static void Passed(string text) { File.AppendAllText(Report, "PASS: " + text + "\n"); }

        sealed class Pose {
            readonly RectTransform target;
            readonly Transform parent;
            readonly Vector3 world, local, scale;
            readonly Quaternion rotation, localRotation;
            readonly Vector2 anchored, size, min, max, pivot;
            readonly Vector3[] corners = new Vector3[4];
            public Pose(RectTransform rect) {
                target=rect; parent=rect.parent; world=rect.position; local=rect.localPosition;
                rotation=rect.rotation; localRotation=rect.localRotation; scale=rect.localScale;
                anchored=rect.anchoredPosition; size=rect.sizeDelta; min=rect.anchorMin;
                max=rect.anchorMax; pivot=rect.pivot; rect.GetWorldCorners(corners);
            }
            public void AssertUnchanged() {
                string label=target.name;
                Assert.That(target.parent, Is.EqualTo(parent), label+" parent");
                Assert.That(Vector3.Distance(target.position,world), Is.LessThan(.00001f), label+" world");
                Assert.That(Vector3.Distance(target.localPosition,local), Is.LessThan(.00001f), label+" local");
                Assert.That(Quaternion.Angle(target.rotation,rotation), Is.LessThan(.01f), label+" rotation");
                Assert.That(Quaternion.Angle(target.localRotation,localRotation), Is.LessThan(.01f), label+" local rotation");
                Assert.That(target.localScale, Is.EqualTo(scale), label+" scale / no repeated entrance animation");
                Assert.That(target.anchoredPosition, Is.EqualTo(anchored), label+" anchored position");
                Assert.That(target.sizeDelta, Is.EqualTo(size), label+" size");
                Assert.That(target.anchorMin, Is.EqualTo(min), label+" anchor min");
                Assert.That(target.anchorMax, Is.EqualTo(max), label+" anchor max");
                Assert.That(target.pivot, Is.EqualTo(pivot), label+" pivot");
                var actual=new Vector3[4];target.GetWorldCorners(actual);
                for(int i=0;i<4;i++)Assert.That(Vector3.Distance(actual[i],corners[i]),Is.LessThan(.0001f),label+" world corner "+i);
            }
        }
        static Pose[] Snapshot(VillageUI ui) => new[]{new Pose((RectTransform)ui.transform),new Pose(ui.panel),new Pose(ui.buttons)};
        static void Stable(Pose[] poses) { Canvas.ForceUpdateCanvases();foreach(var p in poses)p.AssertUnchanged(); }
        static Button Find(VillageUI ui,string label) => ui.buttons.GetComponentsInChildren<Button>().Single(b=>b.name==label);
        static void Click(VillageGame game,string label) {
            // Exercise Button.OnPointerClick with the same event type XRI supplies.
            // This does not simulate physical controller tracking or the hardware ray.
            PointerEventData data=game.player.IsVR ? new TrackedDeviceEventData(EventSystem.current) : new PointerEventData(EventSystem.current);
            data.button=PointerEventData.InputButton.Left;
            ExecuteEvents.Execute(Find(game.ui,label).gameObject,data,ExecuteEvents.pointerClickHandler);
        }
        static IEnumerator Settled() { yield return new WaitForSecondsRealtime(.2f);Canvas.ForceUpdateCanvases(); }
        static IEnumerator Transition(VillageGame g) {
            float deadline=Time.realtimeSinceStartup+40;
            while(g.transitions.Busy){Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline),"Scene transition timed out");yield return null;}
            yield return null;
        }
        static void AtView(VillageGame g) {
            var cam=g.player.View.transform;
            var forward=g.player.IsVR?Vector3.ProjectOnPlane(cam.forward,Vector3.up).normalized:cam.forward;
            Assert.That(Vector3.Distance(g.ui.transform.position,cam.position+forward*2.4f),Is.LessThan(.0001f));
            Assert.That(g.ui.canvas.worldCamera,Is.EqualTo(g.player.View));
        }
        [UnityTest]
        public IEnumerator PagesRemainStableAcrossDesktopAndSimulatedVR() {
            EditorSceneManager.OpenScene("Assets/Scenes/rpgpp_lt_scene_1.0.unity");
            yield return new EnterPlayMode();
            yield return null;
            File.WriteAllText(Report,"Unity Test Framework / actual scenes / Desktop + simulated XR\n");
            VillageStorage.overridePath=Path.GetFullPath("Temp/dialogue-position-save.json");
            try {
                var g=UnityEngine.Object.FindFirstObjectByType<VillageGame>();
                g.hardware.simulation=true;g.recognition.simulation=true;VillageStorage.Simulation=true;
                // Own the test pose: editor mouse input/gravity must not move the desktop view.
                g.player.enabled=false;
                // Prevent hardware pose drivers from overwriting the explicit simulated HMD pose.
                foreach(var driver in g.player.xrRig.GetComponentsInChildren<TrackedPoseDriver>(true))driver.enabled=false;
                for(int mode=0;mode<2;mode++) {
                    typeof(VillagePlayer).GetProperty("IsVR").SetValue(g.player,mode==1);
                    g.player.xrRig.SetActive(mode==1);g.player.desktopCamera.gameObject.SetActive(mode==0);g.player.body.enabled=mode==0;
                    g.NewGame();yield return Transition(g);g.ui.Close();
                    var cam=g.player.View.transform;cam.rotation=Quaternion.Euler(8,32,0);
                    g.ui.Dialogue(0);AtView(g);yield return Settled();
                    var intro=Snapshot(g.ui);
                    for(int page=0;page<3;page++){cam.Rotate(0,-8,0,Space.World);Click(g,"Next");Stable(intro);yield return null;Stable(intro);}
                    Click(g,"Finish conversation");Assert.That(g.state.elder,Is.True);Assert.That(g.ui.IsOpen,Is.False);
                    Passed("mode "+mode+": actual Elder Next events remain fixed while looking left; quest introduction completes");

                    g.ui.Show("Regression","short");yield return Settled();var pose=Snapshot(g.ui);int clicks=0;
                    Action refresh=null;refresh=()=>{clicks++;g.ui.Show("Page "+clicks,clicks%2==0?"short":new string('W',900));for(int a=0;a<1+clicks%6;a++)g.ui.Button("Answer "+a,refresh);};
                    g.ui.Button("Answer 0",refresh);
                    for(int i=0;i<24;i++) {
                        // First 12 clicks keep the view fixed; next 12 translate/turn it.
                        if(i>=12){cam.position+=new Vector3(-.015f,.003f,.01f);cam.Rotate(0,-2,0,Space.World);}
                        Click(g,"Answer "+(i%(1+clicks%6)));Stable(pose);yield return null;Stable(pose);
                        Assert.That(clicks,Is.EqualTo(i+1),"Exactly one callback per pointer click");
                        Assert.That(g.ui.buttons.GetComponentsInChildren<Button>().Length,Is.EqualTo(1+clicks%6));
                    }
                    Passed("mode "+mode+": 24 confirmations, fixed/moving HMD, long/short text, 1-6 answers, layout rebuild and no accumulated drift");
                    g.ui.Close();cam.position+=Vector3.right;cam.Rotate(0,25,0,Space.World);yield return Settled();
                    Assert.That(Vector3.Distance(g.ui.transform.position,cam.position+cam.forward*2.4f),Is.LessThan(.0001f),"Closed HUD still follows view");
                    g.ui.Dialogue(1);AtView(g);yield return Settled();
                    g.ui.gameObject.SetActive(false);cam.position+=Vector3.forward;g.ui.gameObject.SetActive(true);g.ui.Dialogue(1);AtView(g);yield return Settled();
                    g.player.Teleport(g.villageSpawn.position,90);g.ui.Message("After teleport","New spatial context");AtView(g);
                    Passed("mode "+mode+": close/reopen, UI disable/re-enable, teleport and closed HUD follow");
                    g.ui.Close();

                    for(int house=0;house<5;house++) {
                        // Test the common dialogue branches as well as each actual house's NPC offer.
                        g.ui.Dialogue(house);yield return Settled();var dialogue=Snapshot(g.ui);
                        cam.Rotate(0,-10,0,Space.World);Click(g,"Next");Stable(dialogue);Click(g,"Finish conversation");
                        g.Enter(house);yield return Transition(g);
                        Assert.That(g.transitions.Current.houseIndex,Is.EqualTo(house));
                        var actor=g.transitions.Current.GetComponentsInChildren<VillageAction>().Single(a=>a.kind=="dialogue");
                        Assert.That(actor.game,Is.EqualTo(g));g.ui.Close();actor.Use();AtView(g);yield return Settled();
                        Assert.That(g.ui.IsOpen,Is.True);Assert.That(g.ui.GetComponent<TrackedDeviceGraphicRaycaster>().enabled,Is.True);
                        Assert.That(g.ui.GetComponentsInChildren<LayoutGroup>(true),Is.Empty);
                        Assert.That(g.ui.GetComponentsInChildren<ContentSizeFitter>(true),Is.Empty);
                        Assert.That(g.ui.transform.parent,Is.Null,"Shared world-space UI must not inherit HMD motion");
                        // Supply only activity prerequisites; exercise actual failed/successful quest UI callbacks.
                        var progress=g.state;
                        progress.elderTennisWon=progress.elderMemoryRecovered=progress.photograph=true;
                        progress.alchemistDreamWon=progress.alchemistMemoryRecovered=progress.alchemistEvidenceInspected=true;
                        progress.carpenterArcadeWon=progress.carpenterMemoryRecovered=true;
                        progress.technicianGridWon=progress.technicianMemoryRecovered=true;
                        progress.clockRhythmWon=progress.clockMemoryRecovered=true;
                        progress.puzzleSolved[house]=true;
                        var offer=Snapshot(g.ui);g.ui.ObjectQuest(house);Stable(offer);
                        g.recognition.mockOutcome=MockOutcome.WrongObject;
                        Click(g,"Start verification");Stable(offer);Click(g,"Simulate detection");Stable(offer);
                        Assert.That(g.state.clues[house],Is.False);Assert.That(g.state.ObjectVerified(house),Is.False);
                        g.recognition.mockOutcome=MockOutcome.Success;
                        cam.Rotate(0,-10,0,Space.World);
                        Click(g,"Start verification");Stable(offer);Click(g,"Simulate detection");Stable(offer);
                        Assert.That(g.state.ObjectVerified(house),Is.True);Click(g,"Collect clue");Stable(offer);
                        Assert.That(g.state.clues[house],Is.True);Assert.That(g.state.Unlocked,Is.EqualTo(house==4));
                        Click(g,"Close");actor.Use();AtView(g);g.ui.Close();
                        g.Exit();yield return Transition(g);Assert.That(g.house,Is.EqualTo(-1));
                        Passed("mode "+mode+": house "+house+" NPC, scene entry/exit, wrong/correct mock evidence, clue award and reopen");
                    }
                    g.Enter(5);yield return Transition(g);Assert.That(g.house,Is.EqualTo(5));
                    g.Review(0);yield return Settled();var evidence=Snapshot(g.ui);cam.Rotate(0,-15,0,Space.World);g.Review(1);Stable(evidence);
                    g.Exit();yield return Transition(g);
                    Assert.That(VillageStorage.Load().Unlocked,Is.True);
                    Passed("mode "+mode+": five clues persist and unlock sixth house; evidence refresh stable");
                }
                Passed("Complete. Physical HMD tracking, controller ray hit/press/release and on-device rendering still require headset validation.");
            } finally {VillageStorage.overridePath=null;VillageStorage.Simulation=false;Time.timeScale=1;}
            yield return new ExitPlayMode();
        }
    }
}
