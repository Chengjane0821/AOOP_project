using UnityEngine;
namespace ForgottenVillage {
    public sealed class PowerGridHouse : MonoBehaviour {
        public VillageGame game;
        public PowerGridRun run;
        public PlanetaryDefenceRun defence;
        public void Bind(VillageGame owner){Unsubscribe();game=owner;if(defence){defence.house=this;}else if(run){run.house=this;run.RefreshIdle();}Subscribe();}
        void Subscribe(){if(game&&game.hardware){game.hardware.Diagnostic-=HardwareButton;game.hardware.Diagnostic+=HardwareButton;}}
        void Unsubscribe(){if(game&&game.hardware)game.hardware.Diagnostic-=HardwareButton;}
        void HardwareButton(){if(run&&run.AcceptsInput)run.TogglePower();}
        void OnEnable(){Subscribe();}
        void OnDisable(){Unsubscribe();if(run)run.Stop();if(defence)defence.Stop();}
        public void Offer(){
            if(!game||game.house!=3||!game.playing||!game.state.elder)return;
            if(defence){if(game.state.technicianGridWon&&!game.state.technicianMemoryRecovered)Recovery();else defence.Offer();return;}
            if(run.Running){run.PauseMenu();return;}
            if(game.state.technicianGridWon&&!game.state.technicianMemoryRecovered){Recovery();return;}
            game.ui.Show("Technician / Power-grid emergency",game.state.technicianGridWon?
                "You brought the workshop back to life. My recovered diagnostic record may help your investigation.\nYou can replay the emergency panel anytime.":
                "The workshop has gone dark. Help me restore its three circuits.\nSelect A or B, then a machine socket. Keep each load within capacity.\nIf a breaker trips, move loads and RESET. Round 3 needs BACKUP.\nVR: select the generators, sockets and workshop controls.");
            game.ui.Button("Restore power",run.Begin);
            if(game.state.technicianMemoryRecovered)game.ui.Button("Investigate record",()=>game.ui.ObjectQuest(3));
            game.ui.Button("Maybe later",game.ui.Close);
        }
        public void Win(){
            if(!game||!game.playing||game.house!=3)return;
            if(defence){if(defence.Session==null||!defence.Session.Won)return;}
            else if(!run||run.Session==null||!run.Session.Won)return;
            game.state.technicianGridWon=true;game.state.puzzleSolved[3]=true;game.Commit();
            if (!game.state.ObjectVerified(3) && !game.recognition.Waiting) game.recognition.Begin(3);
            if(game.audioFeedback)game.audioFeedback.Success();Recovery();
        }
        public void Recovery(){
            if(!game||game.house!=3||!game.state.technicianGridWon)return;
            game.ui.Show("Technician / I remember","The machines... you brought them back. We repaired this workshop together.\nThe restored controller log records unsafe=true, yet the old software said RUN.\nA repaired reference-based controller correctly says STOP. I can recover both tests for you. Show a cell phone to the camera to verify the record.");
            game.ui.Button("Recover diagnostic log",()=>{
                game.state.faultyTest=Engineering.ControllerAllowsRun(false,true);
                game.state.fixedTest=!Engineering.ControllerAllowsRun(true,true);
                game.state.technicianMemoryRecovered=true;game.Commit();game.ui.InvestigateObject(3);
            });
        }
    }
}
