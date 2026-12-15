using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;
using UnityEngine.UI;

namespace VRTraining.Module3.EditorTools
{
    // 헤드셋 없는 에디터 전용. 열린 모듈 3 씬에서만 명시적으로 실행한다.
    [InitializeOnLoad]
    public static class Module3PlayCheck
    {
        const string Key="Module3.RunningCheck";
        static Module3GameManager g;
        static IEnumerator<float> sequence;
        static double until;
        static float playedUntil;
        static int frame;
        static Vector3 home, end, phone, spawn;
        static Module3PlayCheck()
        {
            EditorApplication.playModeStateChanged += change =>
            {
                if (change==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key,false))
                {
                    SessionState.EraseBool(Key);
                    until=EditorApplication.timeSinceStartup+.7;
                    frame=Time.frameCount;
                    playedUntil=0;
                    sequence=Run();
                    EditorApplication.update+=Tick;
                }
                if (change==PlayModeStateChange.ExitingPlayMode) EditorApplication.update-=Tick;
            };
        }

        [MenuItem("Tools/Module 3/Run desktop Play Mode check")]
        static void StartCheck()
        {
            var scene=SceneManager.GetActiveScene();
            if (scene.isDirty || scene.path!=LabBuilder.Path || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Open the saved Module 3 scene in Edit Mode first.");
                return;
            }
            SessionState.SetBool(Key,true);
            EditorApplication.isPlaying=true;
        }

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup<until || Time.time<playedUntil || Time.frameCount<=frame+2) return;
            try
            {
                if (sequence.MoveNext())
                {
                    playedUntil=Time.time+sequence.Current;
                    frame=Time.frameCount;
                    return;
                }
                Debug.Log("M3_TEST PASS | fail > retry > success > navigation fallback > retry > wire fault / exit checked if configured");
            }
            catch (Exception e) { Debug.LogError("M3_TEST FAIL | "+e); }
            EditorApplication.update-=Tick;
            EditorApplication.isPlaying=false;
        }

        static void Check(bool ok,string name)
        {
            if (!ok) throw new InvalidOperationException(name+" / "+g.State);
            Debug.Log("M3_TEST OK | "+name);
        }

        static void VerifyRig(TrainingPlayer p, TrainingPanel ui)
        {
            var rig=p.rig.GetComponent<OVRCameraRig>();
            var block=p.rig.GetComponent<Meta.XR.BuildingBlocks.BuildingBlock>();
            var manager=p.rig.GetComponent<OVRManager>();
            Check(block && block.BlockId=="e47682b9-c270-40b1-b16d-90b627a5ce1b" &&
                rig && rig.isActiveAndEnabled && manager && manager.isActiveAndEnabled &&
                UnityEngine.Object.FindObjectsByType<OVRCameraRig>(FindObjectsSortMode.None).Length==1 &&
                UnityEngine.Object.FindObjectsByType<OVRManager>(FindObjectsSortMode.None).Length==1,
                "one Meta Camera Rig Building Block and manager");
            Check(new SerializedObject(manager).FindProperty("_trackingOriginType").intValue==(int)OVRManager.TrackingOrigin.FloorLevel &&
                p.rig.position==new Vector3(0,0,-2.96f) && rig.trackingSpace==p.space &&
                rig.centerEyeAnchor==p.eye && !rig.usePerEyeCameras && !rig.disableEyeAnchorCameras,
                "floor, spawn, tracking space and center eye");
            var c=p.eye.GetComponent<Camera>();
            var data=c.GetComponent<UniversalAdditionalCameraData>();
            Check(Camera.main==c && Camera.allCamerasCount==1 && c.isActiveAndEnabled &&
                c.stereoTargetEye==StereoTargetEyeMask.Both && c.targetDisplay==0 && !c.targetTexture &&
                c.cullingMask!=0 && data.allowXRRendering && data.renderType==CameraRenderType.Base,
                "one active camera, both eyes, URP XR output enabled");
            Check(p.eye.GetComponent<AudioListener>().isActiveAndEnabled &&
                UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(x=>x.enabled)==1,
                "one active eye audio listener");
            Check(rig.leftControllerAnchor && rig.rightControllerAnchor && p.palms.Length==2 && p.beams.Length==2 &&
                p.palms.All(x=>x) && p.beams.All(x=>x),"controller anchors, grips and rays");
            Check(ui.eye==p.eye && ui.hud.parent==p.eye && ui.report.parent==p.eye &&
                ui.flash.transform.IsChildOf(p.eye) && !ui.flash.gameObject.activeSelf &&
                p.eye.GetComponentsInChildren<Canvas>(true).Count(x=>x.worldCamera==c)==3,
                "HUD, report and feedback bound to center eye");
        }

        static void Capture(string name)
        {
            string path="Temp/Module3Review/";
            Directory.CreateDirectory(path);
            var c=g.player.eye.GetComponent<Camera>();
            var old=c.targetTexture;
            var active=RenderTexture.active;
            var tex=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
            var snap=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try
            {
                c.targetTexture=tex;
                c.Render();
                RenderTexture.active=tex;
                snap.ReadPixels(new Rect(0,0,1280,720),0,0);
                snap.Apply();
                File.WriteAllBytes(path+name+".png",snap.EncodeToPNG());
                // 중앙 영역에 실제 명암 차이가 있는지 확인한다. 상단 HUD는 제외한다.
                float min=1, max=0;
                for (int y=120;y<540;y+=16)
                for (int x=240;x<1040;x+=16)
                {
                    float value=snap.GetPixel(x,y).grayscale;
                    min=Mathf.Min(min,value);
                    max=Mathf.Max(max,value);
                }
                Check(max-min>.08f,name+" center view has visible contrast");
            }
            finally
            {
                c.targetTexture=old;
                RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(tex);
                UnityEngine.Object.Destroy(snap);
            }
        }

        static void VerifyReset()
        {
            Check(g.State==Stage.PowerOn && g.Holder==-1 && !g.ui.IsOpen && !g.incident.Clear &&
                g.incident.cableEnd.position==end && g.incident.liveLamp.activeSelf &&
                g.receiver.position==phone && g.stick.position==home && g.player.rig.position==spawn &&
                g.Elapsed<.01f && g.incident.sparks.isPlaying,"initial positions, live effects, timer, UI restored");
        }

        static IEnumerator<float> Run()
        {
            g=UnityEngine.Object.FindFirstObjectByType<Module3GameManager>();
            var p=g.player;
            var ui=g.ui;
            var fx=g.incident;
            home=g.stick.position; phone=g.receiver.position; end=fx.cableEnd.position; spawn=p.rig.position;
            VerifyRig(p,ui);
            Check(p.Desktop && g.State==Stage.PowerOn && g.Elapsed>0 && fx.sparks.isPlaying,"start, no self collision");
            Check(g.workerParts.Length>12 && fx.current.clip && fx.call && fx.shock && fx.trip,"body and audio links");
            Check(!g.HandContact(end+Vector3.up*.35f),"near miss");
            yield return 1.2f;
            Capture("Start");
            p.Guide(4); p.Guide(2);
            Check(g.State==Stage.PowerOn && g.Holder==-1,"early phone and tool rejected");
            p.Guide(0);
            yield return .98f;
            float time=g.Elapsed;
            Check(g.State==Stage.Failed && !fx.sparks.isPlaying && ui.IsOpen && ui.reason.text.Contains("작업자"),"hand contact fails");
            p.Guide(1); g.Use(Target.Breaker,0);
            yield return .66f;
            Check(g.Elapsed==time && g.State==Stage.Failed,"latched failure, timer frozen");
            Capture("Failure");
            for (int i=0;i<3;i++)
            {
                Vector3 origin=p.eye.position;
                Check(ui.Hit(new Ray(origin,ui.choices[i].transform.position-origin),out _)==i,"button ray "+i);
            }
            p.rig.position+=Vector3.right;
            ui.Select(0);
            VerifyReset();
            yield return .46f;
            for(int i=0;i<3;i++)
            {
                Vector3 target=g.handles[i].bounds.center;
                Check(g.Aim(new Ray(target-Vector3.forward*.65f,Vector3.forward),out _)==(Target)(i+1),"controller aim "+i);
            }
            fx.PreviewLever(.55f);
            Check(Quaternion.Angle(fx.lever.localRotation,Quaternion.Euler(44,0,0))>35 && g.State==Stage.PowerOn,"partial grip pull leaves power on");
            fx.PreviewLever(0);
            p.Guide(1);
            yield return .46f;
            Check(g.State==Stage.PowerOff && !fx.current.isPlaying && !fx.sparks.isPlaying && fx.offLamp.activeSelf &&
                fx.lever.forward.y>0 && !g.HandContact(end),"trip and safe contact");
            p.Guide(4);
            Check(g.State==Stage.PowerOff,"phone still blocked");
            p.Guide(2);
            yield return .42f;
            Check(g.State==Stage.ToolAcquired && g.stick.position!=home,"gripped stick follows hand");
            g.Release(1);
            Check(g.State==Stage.PowerOff && g.stick.position==home,"release and reacquire");
            p.Guide(2);
            yield return .32f;
            Capture("Tool");
            p.Guide(3);
            yield return .69f;
            Check(fx.Moving || fx.Clear,"contact initiated separation");
            yield return .94f;
            Check(g.State==Stage.WireSeparated && Vector3.Distance(end,fx.cableEnd.position)>.45f,"separated");
            Capture("Separated");
            p.Guide(4);
            yield return .48f;
            Check(g.State==Stage.Calling && g.receiver.position!=phone,"receiver picked up");
            yield return 1.95f;
            Check(g.State==Stage.Success && ui.IsOpen && ui.heading.text=="구조 성공","success");
            time=g.Elapsed;
            yield return .55f;
            Check(time==g.Elapsed,"timer stopped");
            Capture("Success");
            string original=g.nextScene;
            g.nextScene="__M3_MISSING_TEST__";
            ui.Select(1);
            Check(!g.Switching && ui.message.text.Contains("연결"),"missing scene is recoverable");
            g.nextScene=original;
            ui.Select(0);
            VerifyReset();
            yield return .32f;
            p.Guide(5);
            yield return .98f;
            Check(g.State==Stage.Failed && ui.reason.text.Contains("전선"),"hand on live wire");
            yield return .6f;
            // 팀 기본 로비가 빌드에 있는 경우 Play Mode에서만 전환까지 확인한다.
            if (g.lobbyScene=="Lobby" && g.exitOverride.GetPersistentEventCount()==0 &&
                Application.CanStreamedLevelBeLoaded("Lobby"))
            {
                ui.Select(2);
                double deadline=EditorApplication.timeSinceStartup+35;
                while (SceneManager.GetActiveScene().name!="Lobby" && EditorApplication.timeSinceStartup<deadline)
                    yield return .1f;
                if (SceneManager.GetActiveScene().name!="Lobby") throw new InvalidOperationException("Lobby timeout");
                Debug.Log("M3_TEST OK | exit loaded Lobby in Play Mode");
            }
        }
    }
}
