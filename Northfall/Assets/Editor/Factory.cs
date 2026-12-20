using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Northfall.EditorTools
{
    public static class Factory
    {
        const string Output="Assets/Generated", Scene="Assets/Scenes/Island.unity", Data="Assets/Resources/Northfall.asset";
        const string Tex="Assets/Art/Textures/",Geometry="Assets/Art/Models/";
        static readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
        sealed class Part
        {
            public Mesh mesh;
            public Material[] mats;
            public List<Bounds> hit=new List<Bounds>();
        }
        [InitializeOnLoadMethod]
        static void OnOpen()
        {
            if(Application.isBatchMode)return;
            EditorApplication.delayCall+=FirstImport;
        }
        static void FirstImport()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(EditorApplication.isCompiling || EditorApplication.isUpdating)
            {EditorApplication.delayCall+=FirstImport;return;}
            if(!AssetDatabase.LoadAssetAtPath<Library>(Data))
            {
                Prepare();
                var current=EditorSceneManager.GetActiveScene();
                if(!current.isDirty && string.IsNullOrEmpty(current.path))EditorSceneManager.OpenScene(Scene);
            }
        }
        static T Get<T>(string path) where T:Object
        {
            var a=AssetDatabase.LoadAssetAtPath<T>(path);
            if(!a)throw new FileNotFoundException(typeof(T).Name+" missing",path);
            return a;
        }
        static T SaveAsset<T>(string path,T asset) where T:Object
        {
            var old=AssetDatabase.LoadAssetAtPath<T>(path);
            asset.name=Path.GetFileNameWithoutExtension(path);
            if(old)
            {
                EditorUtility.CopySerialized(asset,old);
                EditorUtility.SetDirty(old); Object.DestroyImmediate(asset);return old;
            }
            AssetDatabase.CreateAsset(asset,path);return asset;
        }
        static Material New(string shader)
        {
            var found=Shader.Find(shader);
            if(!found || ShaderUtil.ShaderHasError(found))throw new BuildFailedException("Shader initialization failed: "+shader);
            return new Material(found){enableInstancing=true};
        }
        static Material Mat(string key,Material m)
        {
            return materials[key]=SaveAsset("Assets/Materials/"+key+".mat",m);
        }
        static Material Pbr(string name,string source,Color tint,bool cutout=false)
        {
            Material m=New("Universal Render Pipeline/Lit");
            var diffuse=Get<Texture2D>(Tex+source+(File.Exists(Tex+source+".jpg")?".jpg":".png"));
            m.SetTexture("_BaseMap",diffuse);m.SetColor("_BaseColor",tint);
            if(source!="Fox")
            {
                m.SetTexture("_BumpMap",Get<Texture2D>(Tex+source+"_N.jpg"));m.EnableKeyword("_NORMALMAP");
                m.SetTexture("_MetallicGlossMap",Get<Texture2D>(Tex+source+"_M.png"));
                m.EnableKeyword("_METALLICSPECGLOSSMAP");m.SetFloat("_Smoothness",.84f);
            }
            if(cutout)
            {
                m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",source=="Needle"?.27f:.42f);
                m.SetFloat("_Cull",0);m.SetOverrideTag("RenderType","TransparentCutout");
                m.EnableKeyword("_ALPHATEST_ON");m.renderQueue=(int)RenderQueue.AlphaTest;
            }
            return Mat(name,m);
        }
        static void Materials(Library lib)
        {
            materials.Clear();
            foreach(string k in "Pistol Axe Hammer Boulder Case Drum Grass Fern Bark Needle Log Fox Rust Timber Cement Glove Cloth".Split(' '))
            {
                var tint=k=="Cloth"?new Color(.39f,.48f,.49f):k=="Glove"?new Color(.34f,.29f,.22f):Color.white;
                Pbr(k,k,tint,k=="Grass" || k=="Fern" || k=="Needle");
            }
            Pbr("Alloy","Rust",new Color(.32f,.36f,.42f));
            var ore=Pbr("Ore","Boulder",new Color(1,.52f,.26f));ore.SetFloat("_Metallic",.72f);
            ore.DisableKeyword("_METALLICSPECGLOSSMAP");ore.SetTexture("_MetallicGlossMap",null);EditorUtility.SetDirty(ore);
            var lens=New("Universal Render Pipeline/Unlit");lens.SetColor("_BaseColor",new Color(1,.055f,.012f));Mat("Signal",lens);
            var terrain=New("Northfall/Headland");
            foreach(string k in new[]{"Field","Beach","Cliff"})
            {
                terrain.SetTexture("_"+k,Get<Texture2D>(Tex+k+".jpg"));
                terrain.SetTexture("_"+k+"Normal",Get<Texture2D>(Tex+k+"_N.jpg"));
            }
            lib.ground=Mat("Soil",terrain); lib.sky=Mat("Sky",New("Northfall/Weather"));
            lib.ocean=Mat("Water",New("Northfall/Tide"));
            lib.upgraded=materials["Cement"];lib.armored=materials["Rust"];
            var good=New("Northfall/Blueprint");good.SetColor("_Tint",new Color(.24f,1,.6f,.49f));lib.good=Mat("Allowed",good);
            var bad=New("Northfall/Blueprint");bad.SetColor("_Tint",new Color(1,.18f,.08f,.49f));lib.bad=Mat("Blocked",bad);
        }
        static Vector3 V(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        static Part Decode(string name)
        {
            using var r=new BinaryReader(File.OpenRead(Geometry+name+".bytes"));
            int groups=r.ReadInt32();
            var sub=new int[groups][];var mats=new Material[groups];
            var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();
            for(int j=0;j<groups;j++)
            {
                mats[j]=materials[r.ReadString()];
                int count=r.ReadInt32(),indices=r.ReadInt32(),start=v.Count;
                for(int i=0;i<count;i++){v.Add(V(r));n.Add(V(r));uv.Add(new Vector2(r.ReadSingle(),r.ReadSingle()));}
                sub[j]=new int[indices];
                for(int i=0;i<indices;i++)sub[j][i]=r.ReadInt32()+start;
            }
            var m=new Mesh{name=name,indexFormat=v.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.subMeshCount=groups;
            for(int i=0;i<groups;i++)m.SetTriangles(sub[i],i);
            m.RecalculateTangents();m.RecalculateBounds();
            int poses=r.ReadInt32();
            for(int i=0;i<poses;i++)
            {
                var dv=new Vector3[v.Count];var dn=new Vector3[n.Count];
                for(int j=0;j<v.Count;j++){dv[j]=V(r)-v[j];dn[j]=V(r)-n[j];}
                m.AddBlendShapeFrame("Pose"+i,100,dv,dn,null);
            }
            var p=new Part{mesh=SaveAsset(Output+"/"+name+".asset",m),mats=mats};
            int boxes=r.ReadInt32();
            for(int i=0;i<boxes;i++)p.hit.Add(new Bounds(V(r),V(r)));
            if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException(name);
            return p;
        }
        static Renderer Visual(GameObject root,Part p,string name,bool ore=false)
        {
            var child=new GameObject(name);child.transform.SetParent(root.transform,false);
            Renderer r;
            if(p.mesh.blendShapeCount>0)
            {
                var skin=child.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=p.mesh;
                skin.localBounds=new Bounds(Vector3.up*.45f,new Vector3(1.7f,1.3f,2.4f));r=skin;
            }
            else
            {
                child.AddComponent<MeshFilter>().sharedMesh=p.mesh;r=child.AddComponent<MeshRenderer>();
            }
            r.sharedMaterials=ore?new[]{materials["Ore"]}:p.mats;
            return r;
        }
        static void Box(GameObject o,Vector3 c,Vector3 size)
        {
            var b=o.AddComponent<BoxCollider>();b.center=c;b.size=size;
        }
        static GameObject Prefab(string name,Dictionary<string,Part> parts)
        {
            var o=new GameObject(name);
            try
            {
                bool ore=name=="Ore";string key=ore?"Boulder":name;var part=parts[key];
                var main=Visual(o,part,"Near",ore);
                if(parts.TryGetValue(key+"Far",out var distant))
                {
                    var far=Visual(o,distant,"Far",ore);
                    var group=o.AddComponent<LODGroup>();
                    group.SetLODs(new[]{new LOD(name=="Fir"?.27f:.092f,new[]{main}),new LOD(.004f,new[]{far})});
                    group.RecalculateBounds();
                }
                foreach(var b in part.hit)Box(o,b.center,b.size);
                switch(name)
                {
                    case "Fir":
                        var trunk=o.AddComponent<CapsuleCollider>();trunk.radius=.245f;trunk.height=8;trunk.center=Vector3.up*3.7f;break;
                    case "Log":Box(o,new Vector3(0,.12f,0),new Vector3(2.97f,.28f,.3f));break;
                    case "Ore":case "Boulder":
                        var c=o.AddComponent<MeshCollider>();c.sharedMesh=distant.mesh;break;
                    case "Fox":Box(o,new Vector3(0,.39f,.1f),new Vector3(.42f,.75f,1.05f));break;
                    case "Case":case "Drum":Box(o,part.mesh.bounds.center,part.mesh.bounds.size);break;
                    case "Warden":
                        Box(o,Vector3.zero,new Vector3(1.49f,.65f,1.41f));
                        for(int i=0;i<4;i++)Visual(o,parts["Rotor"],"Rotor"+i).transform.localPosition=
                            new Vector3((i%2==0?1:-1)*.54f,.115f,(i<2?1:-1)*.48f);
                        break;
                }
                if(Enum.TryParse<Kind>(name,out var kind))o.AddComponent<Entity>().kind=kind;
                else if(Enum.TryParse<Piece>(name,out _))o.AddComponent<Entity>().kind=Kind.Structure;
                return PrefabUtility.SaveAsPrefabAsset(o,Output+"/"+name+".prefab");
            }
            finally{Object.DestroyImmediate(o);}
        }
        static T[] Collect<T>(string folder) where T:Object=>AssetDatabase.FindAssets("t:"+typeof(T).Name,new[]{folder})
            .Select(g=>Get<T>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
        static void Configure(Library lib)
        {
            lib.profiles=new RenderPipelineAsset[20];
            for(int q=0;q<4;q++)for(int s=0;s<5;s++)lib.profiles[q*5+s]=Get<RenderPipelineAsset>($"Assets/Rendering/Mobile{q}_{s}.asset");
            GraphicsSettings.defaultRenderPipeline=lib.profiles[19];
            QualitySettings.renderPipeline=lib.profiles[13];
            PlayerSettings.companyName="Northfall";PlayerSettings.productName="Northfall";
            PlayerSettings.colorSpace=ColorSpace.Linear;
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))return;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.northfall.mayak");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait=false;PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
            PlayerSettings.allowedAutorotateToLandscapeLeft=true;PlayerSettings.allowedAutorotateToLandscapeRight=true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.Vulkan,GraphicsDeviceType.OpenGLES3});
            EditorUserBuildSettings.androidBuildSystem=AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.androidBuildSubtarget=MobileTextureSubtarget.ASTC;
            EditorUserBuildSettings.buildAppBundle=false;
        }
        [MenuItem("Northfall/Prepare project")]
        public static void Prepare()
        {
            foreach(var folder in new[]{"Generated","Materials","Resources"})
                if(!AssetDatabase.IsValidFolder("Assets/"+folder))AssetDatabase.CreateFolder("Assets",folder);
            var lib=ScriptableObject.CreateInstance<Library>();
            lib.font=Get<Font>("Assets/Fonts/NotoSans-Bold.ttf");
            lib.icons=Collect<Texture2D>("Assets/Art/Icons");lib.sounds=Collect<AudioClip>("Assets/Audio");
            Configure(lib);Materials(lib);
            var parts=new Dictionary<string,Part>();
            foreach(var path in Directory.GetFiles(Geometry,"*.bytes").OrderBy(p=>p))
            {
                string key=Path.GetFileNameWithoutExtension(path);parts.Add(key,Decode(key));
            }
            var list=new List<GameObject>();
            foreach(string k in parts.Keys.Where(k=>!k.EndsWith("Far") && k!="Rotor").Append("Ore"))list.Add(Prefab(k,parts));
            lib.prefabs=list.ToArray();
            SaveAsset(Data,lib);AssetDatabase.SaveAssets();Validate();
        }
        [MenuItem("Northfall/Validate project")]
        public static void Validate()
        {
            var lib=Get<Library>(Data);lib.Prepare();
            if(lib.prefabs.Any(p=>p==null) || lib.profiles.Any(p=>p==null) || !lib.font ||
               lib.Model("Fox").GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh.blendShapeCount!=56)
                throw new BuildFailedException("Incomplete Northfall library");
            foreach(var prefab in lib.prefabs)
            {
                foreach(var r in prefab.GetComponentsInChildren<Renderer>(true))
                    if(r.sharedMaterials.Any(m=>!m || ShaderUtil.ShaderHasError(m.shader)))throw new BuildFailedException(prefab.name);
            }
            foreach(var m in new[]{lib.ground,lib.sky,lib.ocean,lib.good,lib.bad})
                if(ShaderUtil.ShaderHasError(m.shader))throw new BuildFailedException(m.name);
            foreach(var kind in new[]{"Fir","Log","Ore","Boulder","Case","Fox","Warden","Deck","Wall","Roof","Gate"})
                if(!lib.Model(kind).GetComponent<Entity>() || !lib.Model(kind).GetComponent<Collider>())
                    throw new BuildFailedException("Missing interaction component on "+kind);
            if(lib.icons.Length<74 || lib.sounds.Length<11 || lib.profiles.Length!=20)
                throw new BuildFailedException("Missing UI, sound or pipeline configuration.");
            var s=State.Fresh(735);
            if(!JsonUtility.FromJson<State>(JsonUtility.ToJson(s)).Valid())throw new BuildFailedException("State round trip failed");
            Debug.Log($"Northfall ready. {lib.prefabs.Length} prefabs, {lib.icons.Length} icons, {lib.sounds.Length} sounds.");
        }
        // Invoked only by the headless smoke command in a fresh editor process.
        public static void Smoke()
        {
            if(!Application.isBatchMode || !Environment.GetCommandLineArgs().Contains("-northfallSmoke"))
                throw new BuildFailedException("Use Build.sh smoke or Build.ps1 smoke");
            Prepare();
            EditorSceneManager.OpenScene(Scene,OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }
        [MenuItem("Northfall/Build Android APK")]
        public static void BuildAndroid()
        {
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))
                throw new BuildFailedException("Install Android Build Support, SDK, NDK and OpenJDK in Unity Hub");
            Prepare();
            Directory.CreateDirectory("Builds");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=new[]{Scene},target=BuildTarget.Android,locationPathName="Builds/Northfall.apk",options=BuildOptions.None
            });
            if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException(report.summary.result.ToString());
            Debug.Log("APK: "+report.summary.outputPath);
        }
    }
}
