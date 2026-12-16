using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace SlashDemo.Editor
{
    public static class WildernessModelValidation
    {
        static void Check(bool ok,string error) { if(!ok) throw new Exception(error); }

        public static void VerifyWalk(WildernessModel model,float scale)
        {
            var skin=model.SkinRenderer;
            var mesh=skin.sharedMesh;
            Check(skin.enabled && !ShaderUtil.ShaderHasError(skin.sharedMaterial.shader),"Wilderness renderer disabled or shader failed");
            var uv=mesh.uv;
            var baked=new Mesh();
            try
            {
                int count=model is BearWalkMesh?4:model is ApeAnimation?2:1;
                Vector3 Extremity(int i)=>model switch
                {
                    BearWalkMesh b=>b.PawPosition(i),
                    ApeAnimation a=>a.FootPosition(i),
                    _=>((SnakeAnimation)model).TailPosition
                };
                var ranges=new Bounds[count];
                for(int i=0;i<count;i++) ranges[i]=new Bounds(Extremity(i),Vector3.zero);
                for(int j=0;j<40;j++)
                {
                    model.Advance(Vector2.down*(.05f*scale),.055f,true);
                    model.Refresh();
                    for(int i=0;i<count;i++) ranges[i].Encapsulate(Extremity(i));
                    Bake(skin,baked);
                }
                foreach(var range in ranges)
                    Check(range.size.magnitude>.15f && range.size.y>.09f,"Frozen foot or tail");
                float phase=model.Phase;
                model.Advance(Vector2.left,0,true);
                Check(model.Phase==phase && uv.SequenceEqual(mesh.uv),"Pause or UV drift");
                model.Advance(Vector2.zero,1,false); model.Refresh();
                Check(model.Blend==0,"Gait did not settle");
            }
            finally { UnityEngine.Object.DestroyImmediate(baked); }
        }

        static void Bake(SkinnedMeshRenderer skin,Mesh baked)
        {
            skin.BakeMesh(baked);
            var bounds=skin.localBounds;
            foreach(var p in baked.vertices) if(!float.IsFinite(p.sqrMagnitude) || !bounds.Contains(p)) throw new Exception("Bad vertex on "+skin.name+" "+p);
        }

        [MenuItem("Tools/Slash Demo/Validate Wilderness Models")]
        public static void Validate()
        {
            System.IO.Directory.CreateDirectory("Verification/Artifacts");
            foreach(WildernessCreature kind in Enum.GetValues(typeof(WildernessCreature)))
            foreach(bool compact in new[]{false,true})
            {
                var host=new GameObject("Wilderness preview"){hideFlags=HideFlags.HideAndDontSave};
                var baked=new Mesh();
                try
                {
                    var view=host.AddComponent<ObliqueView>();
                    view.characterScale=1;
                    var camera=new GameObject("Preview camera").AddComponent<Camera>();
                    camera.transform.SetParent(host.transform,false);
                    camera.enabled=false; camera.orthographic=true; camera.aspect=1;
                    camera.nearClipPlane=.1f; camera.farClipPlane=20;
                    var parent=new GameObject("Ground").transform;
                    parent.SetParent(host.transform,false);
                    WildernessModel model=kind switch
                    {
                        WildernessCreature.Bear=>parent.gameObject.AddComponent<BearWalkMesh>(),
                        WildernessCreature.Ape=>parent.gameObject.AddComponent<ApeAnimation>(),
                        _=>parent.gameObject.AddComponent<SnakeAnimation>()
                    };
                    string resource=kind switch { WildernessCreature.Bear=>BearDemon.ArtResource,
                        WildernessCreature.Ape=>ApeDemon.ArtResource,_=>SnakeDemon.ArtResource };
                    string name=resource.Split('/')[1].Split('-')[0];
                    if(compact) name+="-combat";
                    model.Initialize(kind,view,Resources.Load<Texture2D>(resource),compactPreview:compact);
                    var skin=model.SkinRenderer;
                    var mesh=skin.sharedMesh;
                    int triangles=(int)mesh.GetIndexCount(0)/3;
                    var source=WildernessModel.BakeSkin(kind,compact);
                    try
                    {
                        Check(mesh.vertexCount==source.vertexCount && mesh.GetIndexCount(0)==source.GetIndexCount(0),
                            "Wrong detail level or stale baked mesh for "+name);
                        Check(mesh.bindposes.Length==skin.bones.Length,"Mismatched skeleton for "+name);
                    }
                    finally { UnityEngine.Object.DestroyImmediate(source); }
                    Debug.Log($"WILD_MESH {name} {mesh.vertexCount} vertices {triangles} triangles {skin.bones.Length} bones");
                    Check(triangles>0 && mesh.subMeshCount==1 && mesh.boneWeights.Length==mesh.vertexCount,
                        "Expected one nonempty skinned mesh for "+name);
                    for(int i=0;i<360;i+=5)
                    {
                        Vector2 aim=DemoArt.Direction(i);
                        model.Face(aim);
                        Check(Vector3.Dot(model.Root.forward,aim)>.99999f && Vector3.Dot(model.Root.up,Vector3.back)>.99999f,"Facing "+name);
                    }
                    void Attack(int variant,float t)
                    {
                        if(model is BearWalkMesh bear)
                            bear.SetSkillPose(variant==1?1-t:0,variant==1?t:-1,variant==2?t:0,Vector2.down);
                        if(model is SnakeAnimation snake)
                            snake.SetAttackPose(variant==1?1-t:variant==2?t:0,variant==1?Sin(t*PI):0,Vector2.down);
                        if(model is ApeAnimation ape)
                            ape.SetAttackPose(variant==1?ApeCombat.State.PalmSwing:variant==2?ApeCombat.State.PoundAir:ApeCombat.State.Pursuit,t);
                        model.Refresh();
                        Bake(skin,baked);
                    }
                    foreach(var sample in new[]{("front",-90f,6f),("angle",-48f,16f),("side",0f,9f),("back",90f,19f),
                        ("game",-52f,45f),("attack",-30f,18f),("special",-49f,18f)})
                    {
                        var (label,angle,elevation)=sample;
                        view.elevation=elevation;
                        model.Face(DemoArt.Direction(angle));
                        Attack(label=="attack"?1:label=="special"?2:0,label=="special" && kind!=WildernessCreature.Ape?1:.5f);
                        if(label=="front") BloodSaberValidation.WriteSnapshot(baked,name);
                        if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) continue;
                        camera.transform.rotation=view.Rotation;
                        var rotation=Quaternion.Inverse(view.Rotation)*model.Root.rotation;
                        var vertices=baked.vertices;
                        var box=new Bounds(rotation*vertices[0],Vector3.zero);
                        foreach(var v in vertices) box.Encapsulate(rotation*v);
                        camera.orthographicSize=Max(box.extents.x,box.extents.y)*1.12f;
                        camera.transform.position=view.Rotation*(box.center-Vector3.forward*6);
                        BloodSaberValidation.Render(camera,skin,baked,label,name);
                    }
                    for(int n=1;n<=2;n++) for(int i=0;i<=20;i++) Attack(n,i*.05f);
                    Attack(0,0);
                    VerifyWalk(model,1);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(baked);
                    UnityEngine.Object.DestroyImmediate(host);
                }
            }
            Debug.Log("WILDERNESS_MODELS_PASS");
        }
    }
}
