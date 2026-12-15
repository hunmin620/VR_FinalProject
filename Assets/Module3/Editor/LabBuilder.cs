using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using Object = UnityEngine.Object;

namespace VRTraining.Module3.EditorTools
{
    // 모듈 전용 제작 도구. 다른 씬, 빌드 목록, XR 설정은 저장하지 않는다.
    public static partial class LabBuilder
    {
        const string Root = "Assets/Module3/";
        public const string Path = Root + "Scenes/Module3_ElectricShock.unity";
        static Module3GameManager game;
        static IncidentEffects fx;
        static TrainingPlayer player;
        static TrainingPanel ui;
        static Font font;
        static Material overlay;
        static Material ink, slate, pale, wall, floor, blue, wood, red, gold, copper, teal, glow, hot, cyan, white, skin;
        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        static Color C(string hex) { ColorUtility.TryParseHtmlString("#"+hex,out var c); return c; }

        [MenuItem("Tools/Module 3/Create lab scene")]
        public static void Create()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Path))
            {
                Debug.LogWarning("Module 3 already exists. Open the saved scene.");
                return;
            }
            MakeScene();
        }

        public static void MakeScene()
        {
            if (Application.isPlaying || SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Save the open scene first.");
            foreach (string s in new[]{"Scenes","Materials"})
                if (!AssetDatabase.IsValidFolder(Root+s)) AssetDatabase.CreateFolder("Assets/Module3",s);
            font = AssetDatabase.LoadAssetAtPath<Font>(Root+"UI/NanumGothic-Bold.ttf");
            if (!font || !font.HasCharacter('감')) throw new InvalidOperationException("Check Korean font.");
            Palette();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var system=Node(null,"03   |   Rescue director",Vector3.zero).gameObject;
            game=system.AddComponent<Module3GameManager>();
            fx=game.incident=system.AddComponent<IncidentEffects>();
            player=game.player=system.AddComponent<TrainingPlayer>();
            ui=game.ui=system.AddComponent<TrainingPanel>();
            player.game=game;
            Room();
            Rig();
            Incident();
            Equipment();
            Interface();
            if (!EditorSceneManager.SaveScene(scene,Path)) throw new InvalidOperationException("Scene save failed");
            Selection.activeObject=system;
            Debug.Log("M3 | Saved "+Path);
        }

        static Material Mat(string name, string hex, bool unlit=false, string shader=null)
        {
            string path=Root+"Materials/"+name+".mat";
            Material m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m) return m;
            m=new Material(Shader.Find(shader??("Universal Render Pipeline/"+(unlit?"Unlit":"Lit"))));
            m.name=name;
            m.color=C(hex);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",.23f);
            m.enableInstancing=true;
            AssetDatabase.CreateAsset(m,path);
            return m;
        }
        static void Palette()
        {
            ink=Mat("Carbon","192C39"); slate=Mat("Steel","4A6978");
            pale=Mat("Porcelain","D7E7E6"); wall=Mat("Plaster","9FB6C0");
            floor=Mat("Epoxy","657F8D"); blue=Mat("Workwear","16619C");
            wood=Mat("Ash","D58A3B"); red=Mat("Alarm","DC392B"); gold=Mat("Safety","FFB61C");
            copper=Mat("Copper","FF8C3D",true); teal=Mat("Petrol","006D75");
            glow=Mat("Luminous Amber","FFC545",true); hot=Mat("Live","FF392B",true);
            cyan=Mat("Indicator","39F4CE",true); white=Mat("Daylight","EDFFFF",true);
            skin=Mat("Skin","C99068");
            overlay=Mat("Visor","FFFFFF",true,"Module3/Visor");
        }
        static Transform Node(Transform parent,string name,Vector3 pos)
        {
            Transform t=new GameObject(name).transform;
            t.SetParent(parent,false); t.localPosition=pos; return t;
        }
        static Transform Shape(Transform parent,string name,Vector3 pos,Vector3 size,Material mat,
                            PrimitiveType kind=PrimitiveType.Cube,bool collider=false)
        {
            GameObject o=GameObject.CreatePrimitive(kind);
            o.name=name;
            var t=o.transform;
            t.SetParent(parent,false); t.localPosition=pos; t.localScale=size;
            if (!collider) Object.DestroyImmediate(o.GetComponent<Collider>());
            o.GetComponent<Renderer>().sharedMaterial=mat;
            return t;
        }
        static Transform Ball(Transform p,string name,Vector3 pos,Vector3 size,Material m,bool hit=false)
            => Shape(p,name,pos,size,m,PrimitiveType.Sphere,hit);
        static Transform Rod(Transform p,string name,Vector3 a,Vector3 b,float width,Material m,bool hit=false)
        {
            var o=Shape(p,name,(a+b)/2,V(width,(b-a).magnitude/2,width),m,PrimitiveType.Cylinder,hit);
            o.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
            return o;
        }
        static void Prop(Transform p,string asset,Vector3 basePoint,float height,float yaw=0)
        {
            string path=AssetDatabase.FindAssets(asset+" t:Prefab",new[]{"Assets/VNB - Office Set"})
              .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(a=>a.EndsWith("/"+asset+".prefab"));
            if (path==null) return;
            var t=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),p)).transform;
            t.localRotation=Quaternion.Euler(0,yaw,0);
            var renderers=t.GetComponentsInChildren<Renderer>();
            Bounds b=renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            float s=height/b.size.y;
            Vector3 offset=(t.position-V(b.center.x,b.min.y,b.center.z))*s;
            t.localScale*=s; t.position=basePoint+offset;
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }
        static void Room()
        {
            var room=Node(null,"01   |   Electrical lab",Vector3.zero);
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=C("CBDDE8")*.84f;
            RenderSettings.skybox=null;
            var sun=Node(room,"Soft key",V(0,2.9f,0)).gameObject.AddComponent<Light>();
            sun.type=LightType.Directional; sun.intensity=1.15f; sun.transform.rotation=Quaternion.Euler(52,32,0);
            sun.shadows=LightShadows.Soft; sun.shadowStrength=.58f;
            Shape(room,"Floor",V(0,-.06f,-1.3f),V(7,.12f,5.8f),floor,PrimitiveType.Cube,true);
            Shape(room,"Ceiling",V(0,3.2f,-1.3f),V(7,.12f,5.8f),pale);
            for(int i=-3;i<=3;i++) Shape(room,"Seam",V(i,.001f,-1.3f),V(.007f,.001f,5.8f),slate);
            for(int i=-4;i<2;i++) Shape(room,"Seam",V(0,.001f,i),V(7,.001f,.007f),slate);
            for(int i=0;i<4;i++)
            {
                var w=Node(room,"Wall "+(i+1),new[]{V(0,0,1.52f),V(3.46f,0,-1.3f),V(0,0,-4.12f),V(-3.46f,0,-1.3f)}[i]);
                w.localEulerAngles=V(0,i*90,0);
                float width=i%2==0?7:5.7f;
                Shape(w,"Panel",V(0,1.58f,0),V(width,3.16f,.1f),wall,PrimitiveType.Cube,true);
                Shape(w,"Wainscot",V(0,.45f,-.06f),V(width,.9f,.035f),teal);
                Shape(w,"Rail",V(0,.93f,-.06f),V(width,.044f,.045f),pale);
                Shape(w,"Base",V(0,.069f,-.08f),V(width,.135f,.05f),ink);
                Shape(w,"Lintel",V(0,2.97f,-.06f),V(width,.24f,.06f),slate);
                for(int j=-2;j<=2;j++) Shape(w,"Rib",V(j*1.28f,1.91f,-.051f),V(.016f,1.92f,.017f),slate);
            }
            foreach(int sign in new[]{-1,1})
            {
                for (int i=0;i<3;i++)
                {
                    Shape(room,"Light housing",V(sign*1.54f,3.12f,.58f-1.8f*i),V(1.4f,.1f,.47f),slate);
                    Shape(room,"LED",V(sign*1.54f,3.059f,.58f-1.8f*i),V(1.32f,.03f,.4f),white);
                }
                var bench=Node(room,"Workbench",V(2.98f*sign,0,-.58f));
                Shape(bench,"Counter",V(0,.86f,0),V(.82f,.09f,3.6f),pale,PrimitiveType.Cube,true);
                Shape(bench,"Base",V(0,.42f,0),V(.74f,.82f,3.5f),slate);
                for (int j=-2;j<=2;j++)
                {
                    Shape(bench,"Drawer",V(-sign*.385f,.46f,j*.69f),V(.035f,.7f,.64f),wall);
                    Shape(bench,"Pull",V(-sign*.415f,.72f,j*.69f),V(.035f,.047f,.24f),ink);
                }
                Prop(room,"new_monitor",V(3*sign,.91f,-.35f),.54f,sign*90);
                Prop(room,"file_cabinet_medium",V(2.89f*sign,0,-3.38f),1.57f,sign*90);
                var meter=Node(room,"Bench supply",V(sign*2.97f,.906f,.68f));
                meter.localEulerAngles=V(0,sign*29,0);
                Shape(meter,"Chassis",V(0,.18f,0),V(.55f,.36f,.42f),slate);
                Shape(meter,"Front",V(0,.18f,-.219f),V(.491f,.313f,.02f),ink);
                Shape(meter,"LCD",V(-.066f,.21f,-.234f),V(.282f,.143f,.013f),teal);
                Sign(meter,V(-.065f,.21f,-.245f),.266f,.129f,"24.0  V",39);
                foreach (var y in new[]{.113f,.247f})
                    Rod(meter,"Knob",V(.157f,y,-.228f),V(.157f,y,-.288f),.084f,pale);
                Shape(meter,"Ready",V(-.15f,.081f,-.234f),V(.098f,.023f,.011f),cyan);
                Shape(meter,"Fuse",V(-.008f,.081f,-.234f),V(.11f,.023f,.011f),red);
                var ducts=Node(room,"Utility trunk",V(sign*2.23f,0,1.345f));
                foreach (float x in new[]{-.061f,.061f})
                {
                    Rod(ducts,"Conduit",V(x,.1f,0),V(x,2.22f,0),.049f,slate);
                    for (int n=0;n<3;n++) Shape(ducts,"Clamp",V(x,.63f*n+.541f,0),V(.061f,.081f,.078f),ink);
                }
                Shape(ducts,"Junction",V(0,1.28f,-.008f),V(.254f,.342f,.118f),slate);
                Shape(ducts,"Tag",V(0,1.28f,-.074f),V(.121f,.15f,.023f),gold);
                Prop(room,"pile_of_books",V(sign*3,.91f,-1.45f),.16f);
                Shape(room,"Zone",V(0,.003f,sign*1.02f-.11f),V(2.68f,.004f,.035f),gold);
                Shape(room,"Zone",V(sign*1.33f,.003f,-.11f),V(.035f,.004f,2.04f),gold);
                for(int j=0;j<6;j++)
                    Shape(room,"Caution",V(sign*(.84f+j*.085f),.006f,-1.13f),V(.045f,.004f,.038f),ink).localEulerAngles=V(0,30,0);
            }
            Shape(room,"Bay header",V(0,2.47f,1.39f),V(4.85f,.49f,.08f),ink);
            Shape(room,"Stripe",V(-2.31f,2.47f,1.34f),V(.06f,.38f,.022f),glow);
            Sign(room,V(0,2.47f,1.343f),4.6f,.38f,"03     /     전기 실습실                       ELECTRICAL LAB",40);
            // 전압 상태 표시는 차단기와 같이 전환된다.
            Shape(room,"Status display",V(.27f,1.53f,1.377f),V(1.06f,.56f,.09f),ink);
            Shape(room,"Status rim",V(.27f,1.53f,1.318f),V(.99f,.49f,.035f),slate);
            Shape(room,"Status inset",V(.27f,1.53f,1.295f),V(.965f,.465f,.025f),ink);
            Sign(room,V(.27f,1.665f,1.27f),.92f,.147f,"POWER    /    03",40);
            for(int i=0;i<8;i++)
                Shape(room,"Tick",V(-.103f+i*.105f,1.365f,1.271f),V(.081f,.016f,.01f),slate);
            // 작업자와 접지면 사이의 약한 접촉 그림자
            Ball(room,"Contact shade",V(0,.002f,-.18f),V(2.11f,.012f,.75f),slate);
        }
        static void Rig()
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Packages/com.meta.xr.sdk.core/Prefabs/OVRCameraRig.prefab");
            var rig=((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
            player.rig=rig;
            rig.position=V(0,0,-2.96f);
            var settings=new SerializedObject(rig.GetComponent<OVRManager>());
            settings.FindProperty("_trackingOriginType").intValue=(int)OVRManager.TrackingOrigin.FloorLevel;
            settings.ApplyModifiedPropertiesWithoutUndo();
            player.space=rig.Find("TrackingSpace");
            player.eye=ui.eye=player.space.Find("CenterEyeAnchor");
            Camera camera=player.eye.GetComponent<Camera>();
            camera.nearClipPlane=.035f; camera.farClipPlane=35; camera.fieldOfView=68;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=C("2C484F");
            camera.allowHDR=false;
            UnityEngine.Rendering.Universal.UniversalAdditionalCameraData data=
                camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing=false;
            foreach(var o in new Object[]{rig,camera,rig.GetComponent<OVRManager>()})
                PrefabUtility.RecordPrefabInstancePropertyModifications(o);
            player.palms=new Transform[2]; player.beams=new LineRenderer[2];
            var hands=Node(null,"04   |   Touch controllers",Vector3.zero);
            for(int i=0;i<2;i++)
            {
                var palm=player.palms[i]=Node(hands,i==0?"Left grip":"Right grip",Vector3.zero);
                Ball(palm,"Grip",Vector3.zero,V(.093f,.106f,.128f),ink);
                Ball(palm,"Contact",V(0,0,.036f),V(.089f,.092f,.079f),cyan);
                var beam=player.beams[i]=Node(hands,"Aim ray",Vector3.zero).gameObject.AddComponent<LineRenderer>();
                beam.sharedMaterial=cyan; beam.useWorldSpace=true; beam.positionCount=2;
                beam.startWidth=.005f; beam.endWidth=.002f;
                beam.shadowCastingMode=ShadowCastingMode.Off; beam.enabled=false;
                palm.gameObject.SetActive(false);
            }
        }

        static void Incident()
        {
            var parent=Node(null,"02   |   Incident",Vector3.zero);
            var w=fx.worker=Node(parent,"Technician",V(0,0,-.17f));
            Shape(w,"Torso",V(-.30f,.166f,0),V(.54f,.254f,.405f),blue,PrimitiveType.Cube,true);
            Ball(w,"Head",V(-.744f,.166f,0),V(.27f,.25f,.221f),skin,true);
            Ball(w,"Hard hat",V(-.835f,.177f,0),V(.21f,.295f,.27f),gold,true);
            Shape(w,"Brim",V(-.795f,.303f,0),V(.127f,.026f,.27f),gold);
            Rod(w,"Collar",V(-.56f,.16f,0),V(-.66f,.16f,0),.154f,ink,true);
            Shape(w,"Jacket",V(-.305f,.296f,0),V(.522f,.019f,.349f),gold);
            Shape(w,"Zip",V(-.305f,.307f,0),V(.54f,.015f,.067f),ink);
            Shape(w,"Belt",V(-.034f,.158f,0),V(.098f,.263f,.401f),ink,PrimitiveType.Cube,true);
            for(int s=-1;s<=1;s+=2)
            {
                Shape(w,"Closed eye",V(-.749f,.28f,s*.044f),V(.011f,.01f,.028f),ink);
                Shape(w,"Reflective tape",V(-.34f,.311f,s*.11f),V(.43f,.012f,.037f),pale);
                Vector3 elbow=V(-.293f,.101f,s*.33f),hand=V(-.08f,.086f,s*.455f);
                Rod(w,"Upper arm",V(-.514f,.183f,s*.192f),elbow,.162f,blue,true);
                Ball(w,"Elbow",elbow,V(.151f,.15f,.15f),blue,true);
                Rod(w,"Sleeve",elbow,hand,.132f,blue,true);
                Ball(w,"Glove",hand,V(.175f,.123f,.123f),slate,true);
                Vector3 knee=V(.39f,.123f,s*.13f),ankle=V(.765f,.116f,s*.211f);
                Rod(w,"Trousers",V(0,.142f,s*.093f),knee,.194f,ink,true);
                Ball(w,"Knee",knee,V(.201f,.19f,.19f),ink,true);
                Rod(w,"Shin",knee,ankle,.162f,ink,true);
                Rod(w,"Reflector",Vector3.Lerp(knee,ankle,.61f),Vector3.Lerp(knee,ankle,.72f),.165f,gold);
                Shape(w,"Boot",V(.814f,.15f,s*.218f),V(.17f,.281f,.168f),slate,PrimitiveType.Cube,true);
                Shape(w,"Sole",V(.9f,.15f,s*.218f),V(.041f,.282f,.17f),ink);
            }
            game.workerParts=w.GetComponentsInChildren<Collider>();
            var cable=Node(parent,"Damaged cable",Vector3.zero);
            var a=new[]{V(2.53f,.05f,.5f),V(1.65f,.038f,.36f),V(1.24f,.038f,-.46f),V(.7f,.035f,-.89f),V(.34f,.035f,-.89f),
                        V(-.18f,.27f,-.50f),V(-.29f,.336f,-.22f)};
            fx.wirePoints=a.Select((pt,i)=>Node(cable,"Knot "+i,pt)).ToArray();
            fx.cableEnd=fx.wirePoints.Last();
            // 피복 끝을 심선과 함께 이동한다.
            fx.wirePoints[a.Length-2].SetParent(fx.cableEnd,true);
            fx.separatedTarget=Node(cable,"Clear position",V(.42f,.104f,-.68f));
            fx.wireSegments=new Transform[a.Length-1];
            for(int i=0;i<a.Length-1;i++)
                fx.wireSegments[i]=Rod(cable,"Section "+i,a[i],a[i+1],.05f,i==a.Length-2?copper:red);
            fx.RefreshCable();
            var arc=Node(parent,"Arc",a.Last()+V(0,.05f,0));
            fx.arcLight=arc.gameObject.AddComponent<Light>(); fx.arcLight.color=C("5ECEFF"); fx.arcLight.range=1.14f;
            var ps=fx.sparks=arc.gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;
            main.duration=1; main.loop=true; main.startSpeed=new ParticleSystem.MinMaxCurve(.65f,2.55f);
            main.startSize=new ParticleSystem.MinMaxCurve(.009f,.028f); main.startLifetime=.21f;
            main.gravityModifier=.49f; main.maxParticles=64; main.playOnAwake=false;
            var shape=ps.shape; shape.shapeType=ParticleSystemShapeType.Hemisphere; shape.radius=.032f;
            arc.localEulerAngles=V(-90,0,0);
            var emission=ps.emission; emission.rateOverTime=46;
            emission.SetBursts(new[]{new ParticleSystem.Burst(.08f,(short)15, (short)18, 3, .32f)});
            var pr=ps.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial=white;
            pr.renderMode=ParticleSystemRenderMode.Stretch; pr.velocityScale=.034f; pr.lengthScale=1.9f;
            fx.current=arc.gameObject.AddComponent<AudioSource>();
            fx.current.playOnAwake=false; fx.current.loop=true; fx.current.spatialBlend=.6f;
            fx.current.clip=Clip("ArcLoop"); fx.current.volume=.64f;
            fx.feedback=game.gameObject.AddComponent<AudioSource>(); fx.feedback.playOnAwake=false;
            fx.trip=Clip("Breaker"); fx.shock=Clip("Fault"); fx.call=Clip("Dispatch");
        }
        static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Audio/"+name+".wav");
        static void Equipment()
        {
            Transform p=Node(null,"05   |   Rescue stations",Vector3.zero);
            game.handles=new Collider[3];
            for(int i=0;i<3;i++)
            {
                float x=new[]{-1.57f,-.775f,1.46f}[i];
                Transform unit=Node(p,new[]{"Main disconnect","Tool rack","Emergency station"}[i],V(x,0,1.4f));
                Material m=i==0?gold:i==1?teal:red;
                Shape(unit,"Sign board",V(0,1.99f,-.03f),V(.7f,.194f,.08f),ink);
                Sign(unit,V(0,1.99f,-.076f),.679f,.18f,new[]{"01   전력 차단기","02   나무 막대","04   비상 전화"}[i],38);
                Shape(unit,"Housing",V(0,i==1?.97f:1.4f,-.06f),V(.554f,i==1?1.67f:.784f,.14f),m);
                if (i==0)
                {
                    Shape(unit,"Panel",V(0,1.41f,-.14f),V(.444f,.63f,.04f),ink);
                    fx.liveLamp=Shape(unit,"LIVE",V(.143f,1.651f,-.166f),V(.062f,.062f,.017f),hot).gameObject;
                    fx.offLamp=Shape(unit,"SAFE",V(.143f,1.158f,-.166f),V(.062f,.062f,.017f),cyan).gameObject;
                    var on=Node(p,"Live display",V(.27f,1.497f,1.27f));
                    var off=Node(p,"Disconnected display",on.position);
                    Shape(on,"Lamp",V(-.318f,0,0),V(.062f,.121f,.02f),hot);
                    Shape(off,"Lamp",V(-.318f,0,0),V(.062f,.121f,.02f),cyan);
                    Sign(on,V(.07f,0,0),.65f,.185f,"통전 중",55);
                    Sign(off,V(.07f,0,0),.65f,.185f,"차단 완료",55);
                    fx.liveLamp.transform.SetParent(on,true);
                    fx.offLamp.transform.SetParent(off,true);
                    fx.liveLamp=on.gameObject; fx.offLamp=off.gameObject;
                    fx.offLamp.SetActive(false);
                    Sign(unit,V(-.06f,1.648f,-.17f),.24f,.125f,"ON",52);
                    Sign(unit,V(-.06f,1.159f,-.17f),.24f,.125f,"OFF",52);
                    fx.lever=Node(unit,"Lever",V(0,1.404f,-.167f));
                    fx.lever.localEulerAngles=V(44,0,0);
                    foreach (var s in new[]{1,-1}) Shape(fx.lever,"Arm",V(.093f*s,0,-.098f),V(.039f,.041f,.21f),pale);
                    Rod(fx.lever,"Handle",V(-.174f,0,-.205f),V(.174f,0,-.205f),.082f,red);
                    game.handles[0]=HitBox(unit,V(0,1.41f,-.23f),V(.56f,.79f,.28f));
                }
                if(i==1)
                {
                    foreach(float y in new[]{.38f,1.34f}) Shape(unit,"Cradle",V(0,y,-.181f),V(.3f,.066f,.113f),ink);
                    game.stick=Node(unit,"Insulated tool (simulation)",V(0,1.54f,-.267f));
                    game.stick.localEulerAngles=V(90,0,0);
                    Rod(game.stick,"Wood shaft",V(0,0,-.15f),V(0,0,1.32f),.059f,wood);
                    Rod(game.stick,"Grip",V(0,0,-.1f),V(0,0,.11f),.073f,ink);
                    Rod(game.stick,"Band",V(0,0,.109f),V(0,0,.155f),.073f,gold);
                    Rod(game.stick,"Contact band",V(0,0,1.235f),V(0,0,1.325f),.065f,cyan);
                    game.tip=Node(game.stick,"Tip",V(0,0,1.325f));
                    game.handles[1]=HitBox(game.stick,V(0,0,.575f),V(.37f,.18f,1.53f));
                }
                if(i==2)
                {
                    Shape(unit,"Dial",V(0,1.408f,-.145f),V(.448f,.68f,.056f),ink);
                    Sign(unit,V(.075f,1.574f,-.182f),.24f,.21f,"119",60);
                    for (int j=0;j<12;j++) Shape(unit,"Key",V(.007f+j%3*.069f,1.404f-j/3*.073f,-.187f),V(.047f,.046f,.03f),j==11?cyan:pale);
                    game.receiver=Node(unit,"Receiver",V(-.141f,1.407f,-.259f));
                    Shape(game.receiver,"Handle",Vector3.zero,V(.082f,.47f,.069f),red);
                    foreach(int s in new[]{-1,1})
                    {
                        Shape(game.receiver,"Earpiece",V(0,s*.214f,.016f),V(.124f,.115f,.129f),red);
                        Shape(game.receiver,"Pad",V(0,s*.214f,.085f),V(.11f,.099f,.02f),slate);
                    }
                    game.handles[2]=HitBox(unit,V(0,1.412f,-.208f),V(.57f,.785f,.25f));
                }
            }
            game.markers=new GameObject[4];
            Vector3[] points={V(-1.57f,1.87f,.993f),V(-.775f,1.86f,.99f),V(-.27f,.66f,-.2f),V(1.46f,1.86f,.98f)};
            for(int i=0;i<4;i++)
            {
                var marker=Node(p,"Step "+(i+1),points[i]);
                foreach(int s in new[]{-1,1}) Shape(marker,"Chevron",V(s*.052f,0,0),V(.147f,.039f,.04f),glow).localEulerAngles=V(0,0,35*s);
                marker.gameObject.SetActive(i==0);
                game.markers[i]=marker.gameObject;
            }
        }
        static BoxCollider HitBox(Transform t,Vector3 center,Vector3 size)
        {
            var box=t.gameObject.AddComponent<BoxCollider>();
            box.center=center; box.size=size; box.isTrigger=true; return box;
        }
    }
}
