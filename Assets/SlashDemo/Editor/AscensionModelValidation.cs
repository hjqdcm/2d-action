using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Path = SlashDemo.AscensionCultivator.Path;

namespace SlashDemo.Editor
{
    public static class AscensionModelValidation
    {
        static void Check(bool ok,string error) { if(!ok) throw new Exception(error); }

        [MenuItem("Tools/Slash Demo/Validate 360 Ascension")]
        public static void Validate()
        {
            System.IO.Directory.CreateDirectory("Verification/Artifacts");
            var host=new GameObject("Cultivator previews"){hideFlags=HideFlags.HideAndDontSave};
            var rig=new GameObject("Camera"){hideFlags=HideFlags.HideAndDontSave};
            var baked=new Mesh();
            try
            {
                var view=host.AddComponent<ObliqueView>();
                var camera=rig.AddComponent<Camera>();
                camera.enabled=false; camera.orthographic=true; camera.aspect=1;
                camera.nearClipPlane=.1f; camera.farClipPlane=20;
                foreach(Path path in Enum.GetValues(typeof(Path)))
                {
                    string name=path+"Cultivator";
                    var art=Resources.Load<Texture2D>("SlashDemo/Cultivators/"+name+"-v1");
                    view.characterScale=1;
                    using var model=new AscensionModel(host.transform,view,path,art);
                    var renderer=model.Renderer;
                    var mesh=renderer.sharedMesh;
                    Check(mesh.vertexCount>10000 && mesh.vertexCount<45000 && mesh.subMeshCount==1,name+" mesh budget");
                    Check(!ShaderUtil.ShaderHasError(renderer.sharedMaterial.shader),name+" shader");
                    foreach(float elevation in new[]{30f,45f,65f})
                    for(int i=0;i<360;i+=5)
                    {
                        Vector2 aim=DemoArt.Direction(i);
                        view.elevation=elevation;
                        model.Advance(1/60f,aim*.052f,aim);
                        model.Pose(-1,0,0);
                        Check(Vector3.Dot(model.Root.forward,aim)>.99999f &&
                            Vector3.Dot(model.Root.up,ObliqueProjection.GroundNormal)>.99999f,name+" facing");
                    }
                    model.Reset();
                    for(int skill=0;skill<4;skill++)
                    {
                        model.Pose(skill,1,0);
                        Vector3 start=model.Grip;
                        for(int i=0;i<=4;i++)
                        {
                            model.Pose(skill,1,i*.25f);
                            renderer.BakeMesh(baked);
                            foreach(var v in baked.vertices)
                                Check(float.IsFinite(v.sqrMagnitude) && renderer.localBounds.Contains(v),"Invalid skin or bounds");
                        }
                        Check((start-model.Grip).sqrMagnitude>.0003f,name+" stationary hand "+skill);
                    }
                    foreach(var sample in new[]{
                        ("front",-90f,5f),("angle",-61f,16f),("side",0f,11f),("back",90f,10f),
                        ("game",-74f,45f),("run",-35f,24f),("attack",-37f,23f),("ultimate",-65f,22f)})
                    {
                        model.Reset();
                        view.elevation=sample.Item3;
                        var aim=DemoArt.Direction(sample.Item2);
                        model.Face(aim);
                        if(sample.Item1=="run")
                            for(int i=0;i<9;i++) model.Advance(.016f,aim*.053f,aim);
                        if(sample.Item1=="attack") model.Pose(0,1,.7f);
                        else if(sample.Item1=="ultimate") model.Pose(2,1,0);
                        else model.Pose(-1,0,0);
                        renderer.BakeMesh(baked);
                        if(sample.Item1=="front") BloodSaberValidation.WriteSnapshot(baked,name);
                        if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) continue;
                        camera.orthographicSize=sample.Item1=="ultimate" || sample.Item1=="attack"?1.11f:.88f;
                        camera.transform.position=-ObliqueProjection.Forward(view.elevation)*6+view.Up*(.74f*Mathf.Cos(view.elevation*Mathf.Deg2Rad));
                        camera.transform.rotation=view.Rotation;
                        BloodSaberValidation.Render(camera,model,baked,sample.Item1,name);
                    }
                    Debug.Log($"ASCENSION_MODEL_PASS {name} {mesh.vertexCount} vertices, {mesh.triangles.Length/3} triangles, {renderer.bones.Length} bones");
                }
                if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null) RenderLineup(camera,view);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(baked);
                UnityEngine.Object.DestroyImmediate(host);
                UnityEngine.Object.DestroyImmediate(rig);
            }
        }

        static void RenderLineup(Camera camera, ObliqueView view)
        {
            const int w=1920, h=864;
            var meshes=new Mesh[4];
            var models=new AscensionModel[4];
            var target=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;
            var pixels=new Texture2D(w,h,TextureFormat.RGB24,false);
            try
            {
                view.elevation=10;
                camera.aspect=(float)w/h;
                camera.orthographicSize=.87f;
                camera.transform.position=-ObliqueProjection.Forward(view.elevation)*6+view.Up*.73f;
                camera.transform.rotation=view.Rotation;
                using var commands=new CommandBuffer();
                commands.SetRenderTarget(target);
                commands.SetViewport(new Rect(0,0,w,h));
                commands.ClearRenderTarget(true,true,new Color(.028f,.048f,.066f,1));
                commands.SetViewProjectionMatrices(camera.worldToCameraMatrix,camera.projectionMatrix);
                for(int i=0;i<4;i++)
                {
                    var path=(Path)i;
                    var texture=Resources.Load<Texture2D>("SlashDemo/Cultivators/"+path+"Cultivator-v1");
                    var model=models[i]=new AscensionModel(view.transform,view,path,texture);
                    model.Face(DemoArt.Direction(-72));
                    model.Pose(-1,0,0);
                    model.Root.localPosition=Vector3.right*((i-1.5f)*.94f);
                    meshes[i]=new Mesh();
                    model.Renderer.BakeMesh(meshes[i]);
                    commands.DrawMesh(meshes[i],Matrix4x4.TRS(model.Root.position,model.Root.rotation,Vector3.one),model.Renderer.sharedMaterial,0,0);
                }
                Graphics.ExecuteCommandBuffer(commands);
                RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,w,h),0,0); pixels.Apply();
                System.IO.File.WriteAllBytes("Verification/Artifacts/Ascension-Lineup.png",pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(pixels);
                foreach(var model in models) model?.Dispose();
                foreach(var mesh in meshes) if(mesh) UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        public static void RunBatch()
        {
            try
            {
                Validate();
                BloodSaberValidation.Validate();
                AscensionChallengeValidation.RunBatch();
            }
            catch(Exception error)
            {
                Debug.LogException(error);
                EditorApplication.Exit(1);
            }
        }
    }
}
