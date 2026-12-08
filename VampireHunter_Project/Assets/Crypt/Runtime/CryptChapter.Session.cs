using UnityEngine;

namespace VampireHunter.Crypt
{
    public sealed partial class CryptChapter
    {
        static readonly Rect SaveNoticeHud=new Rect(24,115,420,148);
        public bool FocusPaused { get; private set; }
        public bool SessionBlocked => FocusPaused || SaveRecoveryRequired;
        bool windowFocused=true,focusPausedPresentation,previousPresentationPause;
        DemoPresentation suspendedPresentation;

        void OnApplicationFocus(bool focused){if(!Application.isBatchMode)SetWindowFocus(focused);}
        void OnApplicationPause(bool paused){if(!Application.isBatchMode)SetWindowFocus(!paused);}
        // The same callback path is exercised by the real Play Mode verification.
        public void SetWindowFocus(bool focused)
        {
            windowFocused=focused;
            if(focused || FocusPaused)return;
            FocusPaused=true;inputFrame=default;
            suspendedPresentation=movement && movement.viewCamera?movement.viewCamera.GetComponent<DemoPresentation>():null;
            focusPausedPresentation=suspendedPresentation && suspendedPresentation.IsPlaying;
            if(focusPausedPresentation)
            {
                previousPresentationPause=suspendedPresentation.Paused;
                suspendedPresentation.SetPaused(true);suspendedPresentation.SetSuspended(true);
            }
            ApplyPause();
        }
        public bool ResumeAfterFocus()
        {
            if(!FocusPaused || !windowFocused)return false;
            ReleaseSessionPause();FocusPaused=false;
            ApplyPause();DemoGameplayGate.DrainInput();return true;
        }
        void ReleaseSessionPause()
        {
            if(suspendedPresentation)
            {
                suspendedPresentation.SetSuspended(false);
                if(focusPausedPresentation)suspendedPresentation.SetPaused(previousPresentationPause);
            }
            focusPausedPresentation=false;suspendedPresentation=null;
        }
        void LateUpdate(){if(SessionBlocked)ApplyPause();}
        void ProcessSessionInput()
        {
            inputFrame=default;
            if(FocusPaused && windowFocused && Input.GetKeyDown(KeyCode.Escape))ResumeAfterFocus();
        }
        bool DrawSessionOverlay()
        {
            if(!SessionBlocked)return false;
            var oldMatrix=GUI.matrix;var oldColor=GUI.color;bool oldEnabled=GUI.enabled;
            GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/1440f,Screen.height/900f,1));
            GUI.color=new Color(.015f,.018f,.025f,.97f);GUI.DrawTexture(new Rect(0,0,1440,900),Texture2D.whiteTexture);GUI.color=Color.white;
            var heading=new GUIStyle(GUI.skin.label){fontSize=28,alignment=TextAnchor.MiddleCenter,wordWrap=true};
            var body=new GUIStyle(GUI.skin.label){fontSize=19,alignment=TextAnchor.MiddleCenter,wordWrap=true};
            GUI.enabled=windowFocused;
            if(FocusPaused)
            {
                GUI.Label(new Rect(360,290,720,65),"PAUSED",heading);
                GUI.Label(new Rect(360,365,720,90),"The game paused when you switched windows.\nResume when you are ready.",body);
                if(GUI.Button(new Rect(460,500,520,52),"Resume / Esc"))ResumeAfterFocus();
            }
            else
            {
                GUI.Label(new Rect(330,245,780,70),"SAVE COULD NOT BE READ",heading);
                GUI.Label(new Rect(330,325,780,115),"Your previous save files have been kept.\nRetry loading, or start again while keeping a recovery copy of the old files.",body);
                if(GUI.Button(new Rect(400,470,640,50),"Retry loading save"))RetrySaveRecovery();
                if(GUI.Button(new Rect(400,540,640,50),"Start new game / keep previous save files"))StartNewGameKeepingSave();
                if(!string.IsNullOrEmpty(SaveNotice))GUI.Label(new Rect(330,620,780,100),SaveNotice,body);
            }
            GUI.enabled=oldEnabled;GUI.color=oldColor;GUI.matrix=oldMatrix;return true;
        }
        void DrawSaveNotice()
        {
            if(string.IsNullOrEmpty(SaveNotice))return;
            var matrix=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/1440f,Screen.height/900f,1));
            Panel(SaveNoticeHud);
            GUI.Label(new Rect(38,125,390,89),SaveNotice,new GUIStyle(GUI.skin.label){fontSize=17,wordWrap=true});
            if(GUI.Button(new Rect(38,222,390,30),SaveWriteFailed?"Retry saving progress":"Dismiss"))
            {if(SaveWriteFailed)Save();else SaveNotice=null;}
            GUI.matrix=matrix;
        }
    }
}
