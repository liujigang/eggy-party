#if DEVELOPMENT_BUILD && UNITY_STANDALONE
using UnityEngine;
using System.Collections;
using System.IO;

/// <summary>桌面开发版的场景冒烟测试。通过固定输入检查移动、机关、角色交互和乘坐流程，并输出截图。</summary>
public class PlazaSmoke : MonoBehaviour
{
    /// <summary>仅在命令行带有 -plaza-test 时创建测试对象，避免正常启动开发版时接管玩家。</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch()
    {
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-plaza-test")>=0)
            new GameObject("Smoke").AddComponent<PlazaSmoke>();
    }

    int failures;
    /// <summary>记录一项检查的结果。失败时累加计数，继续执行后续检查。</summary>
    void Check(string label,bool pass)
    {
        Debug.Log("CHECK "+label+" "+pass);
        if(!pass) failures++;
    }

    /// <summary>接管玩家输入，依次模拟测试路线。结束时把失败数写入日志并作为退出码。</summary>
    IEnumerator Start()
    {
        var plaza=FindFirstObjectByType<Plaza>();
        plaza.PlayingTest=true;
        var t=plaza.player.transform;
        // 每步按 1/60 秒推进。跳跃和翻滚只在第一步按下，模拟一次真实按键。
        void Steps(int n,float x=0,float y=0,bool jump=false,bool roll=false)
        {
            for(int i=0;i<n;i++) plaza.Step(new Vector2(x,y),i==0&&jump,i==0&&roll,1/60f);
        }
        Steps(20);
        for(int i=0;i<10;i++) yield return null;
        Check("spawn",plaza.player.isGrounded);
        yield return new WaitForEndOfFrame();
        var camera=FindFirstObjectByType<Camera>();
        // 临时让摄像机渲染到指定尺寸的纹理，读取像素后解除绑定并释放资源。
        void Photograph(int w,int h,string file)
        {
            var buffer=new RenderTexture(w,h,24);
            camera.targetTexture=buffer;
            camera.Render();
            RenderTexture.active=buffer;
            var photo=new Texture2D(w,h,TextureFormat.RGB24,false);
            photo.ReadPixels(new Rect(0,0,w,h),0,0);
            photo.Apply();
            camera.targetTexture=null;
            RenderTexture.active=null;
            buffer.Release();
            File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(),file),photo.EncodeToPNG());
            Destroy(photo);
        }
        Photograph(1560,720,"preview.png");
        // 只让头像摄像机看到临时移到第 9 层的角色部件，避免把场景背景画进图标。
        var icon=new GameObject("Portrait").AddComponent<Camera>();
        var parts=t.GetComponentsInChildren<MeshRenderer>();
        foreach(var part in parts) part.gameObject.layer=9;
        icon.cullingMask=1<<9;
        icon.clearFlags=CameraClearFlags.SolidColor;
        icon.backgroundColor=new Color(.095f,.73f,.91f);
        icon.fieldOfView=29;
        icon.farClipPlane=4.4f;
        icon.transform.position=t.position+new Vector3(.66f,1.065f,3.6f);
        icon.transform.LookAt(t.position+Vector3.up*1.116f);
        icon.transform.Rotate(0,0,-9);
        camera=icon;
        Photograph(1024,1024,"Bunny.png");
        foreach(var part in parts) part.gameObject.layer=0;
        Destroy(icon.gameObject);
        camera=plaza.view;
        var oldPosition=camera.transform.position;
        var oldRotation=camera.transform.rotation;
        camera.orthographic=true;
        camera.orthographicSize=38;
        camera.transform.position=new Vector3(0,61,-28);
        camera.transform.LookAt(Vector3.zero);
        Photograph(1440,1000,"Island.png");
        camera.orthographic=false;
        void SceneView(Vector3 eye,Vector3 target,string file)
        {
            camera.transform.position=eye;
            camera.transform.LookAt(target);
            Photograph(1320,800,file);
        }
        SceneView(new Vector3(6.4f,3.2f,-8.2f),Fairground.Roundabout+Vector3.up*2.65f,"Carousel.png");
        SceneView(new Vector3(1.8f,5.3f,-1),Fairground.WheelBase+Vector3.up*6.4f,"Wheel.png");
        SceneView(new Vector3(-16,3,-2),new Vector3(-28,4,-4),"Windmill.png");
        camera.transform.SetPositionAndRotation(oldPosition,oldRotation);
        Steps(20,0,1,true);
        Check("jump",t.position.y>1.6f);
        Steps(52,0,1);
        Check("run and collect",plaza.Score>0 && t.position.z>-6);
        Steps(12,0,1,false,true);
        Check("roll",plaza.RollTime>0);
        foreach(var pad in plaza.park.pads)
        {
            plaza.Respawn();
            plaza.Place(pad+Vector3.up*.45f);
            Steps(45);
            Check("pad "+pad,t.position.y>6);
        }
        plaza.Respawn();
        plaza.Place(new Vector3(8,.62f,7));
        Steps(60);
        Check("spin",t.position.z<6 && t.position.y>.38f);
        plaza.Respawn();
        plaza.Place(new Vector3(-9,5.1f,6));
        Steps(18,0,-1);
        Check("slide entry",plaza.Sliding);
        Steps(80);
        Check("slide exit",!plaza.Sliding && t.position.z<-5 && t.position.y<.2f);
        plaza.Respawn();
        plaza.Place(new Vector3(2.2f,.12f,-7));
        Steps(26,0,1);
        Check("kick",plaza.park.football.velocity.z>3);
        plaza.Respawn();
        Steps(10);
        Steps(67,-1,1);
        Check("spawn to bounce",plaza.VerticalSpeed>3);
        plaza.Respawn();
        Steps(10);
        Steps(65,0,1);
        Steps(12,0,1,true);
        Check("run jump",t.position.y>1);
        plaza.Respawn();
        plaza.Place(new Vector3(-14,.1f,-5));
        Steps(8);
        for(int i=0;i<4;i++)
        {
            Steps(50,0,.53f,true);
            Steps(10);
        }
        Check("stair climb", t.position.y>4.8f);
        plaza.Place(Vector3.down*8);
        Steps(8);
        Check("respawn",Vector3.Distance(t.position,Plaza.Spawn)<.25f);
        var npc=plaza.npcs;
        // 除了交互行为，还检查角色表、字体和几何规模，便于定位资源或绘制成本的回归。
        Check("catalog",NpcCatalog.Validate() && npc.count==17);
        var group=plaza.transform.Find("Cloud folk");
        int vertices=0;
        foreach(var filter in group.GetComponentsInChildren<MeshFilter>(true)) vertices+=filter.sharedMesh.vertexCount;
        int renderers=group.GetComponentsInChildren<MeshRenderer>(true).Length;
        Debug.Log("NPC geometry "+vertices+" vertices, "+renderers+" renderers");
        Check("geometry",vertices<34000 && renderers<85 && group.GetComponentsInChildren<Collider>(true).Length==0);
        Check("Chinese font",Resources.Load<Font>("NpcFont")!=null);
        bool inside=true;
        for(int i=0;i<12;i++)
        {
            plaza.Place(Island.Polar(i*30,33)+Vector3.up*.13f);
            Steps(10);
            inside &= plaza.player.isGrounded;
        }
        Check("expanded walkable rim",inside);
        plaza.Place(Vector3.forward*(Island.Radius+1));
        Steps(60);
        Check("new rim respawn",Vector3.Distance(t.position,Plaza.Spawn)<.25f);

        // 每次访问先定位到角色附近并推进模拟，确保提示由真实的距离判定产生。
        void Visit(NpcId id)
        {
            plaza.Respawn();
            var pos=npc.Actor(id).position;
            plaza.Place(pos+Vector3.up*.1f+(id==NpcId.Doctor?Vector3.right:Vector3.back)*1.22f);
            Steps(6);
            Check("prompt "+id,npc.prompt==id);
            npc.Interact();
        }
        Visit(NpcId.Yolk);
        int before=plaza.Score;
        npc.Close();
        Check("insufficient stars",plaza.Score==before && npc.completed(NpcId.Yolk)==0);
        for(int i=0;i<plaza.park.stars.Length;i++)
        {
            plaza.Place(plaza.park.stars[i]-.8f*Vector3.up);
            Steps(1);
        }
        Check("all stars reachable",plaza.Score==16);
        foreach(var def in NpcCatalog.All)
        {
            var actor=npc.Actor(def.id);
            var model=actor.body.root;
            int size=0;
            foreach(var mesh in model.GetComponentsInChildren<MeshFilter>()) size+=mesh.sharedMesh.vertexCount;
            Check("budget "+def.id,size<=2000 && model.GetComponentsInChildren<MeshRenderer>().Length<=5);
            Visit(def.id);
            var at=t.position;
            Steps(40,1,0,true,true);
            Check("talk "+def.id,npc.Talking && (t.position-at).sqrMagnitude<.02f);
            npc.Interact();
            Steps(100); npc.Interact();
            Steps(100); npc.Interact();
            Check("complete "+def.id,!npc.Talking && actor.completed==1);
            npc.Close();
            if(def.id==NpcId.Doctor)
            {
                Steps(115);
                npc.Interact(); npc.Close();
                Check("one effect per cooldown",actor.completed==1);
            }
            if(def.id==NpcId.Imp)
            {
                Steps(3);
                Check("music nearby",npc.Actor(NpcId.Duelist).pose==NpcPose.Dance);
                Steps(490);
                Check("reset music and power",npc.Actor(NpcId.Duelist).pose==NpcPose.Guard && plaza.power.timer==0);
            }
            if(def.id==NpcId.Yolk) Check("spend ten",plaza.Score==6 && plaza.power.timer>0);
            if(def.id==NpcId.Duelist) Check("volley",plaza.park.football.velocity.magnitude>8);
            if(def.id==NpcId.Balloon)
            {
                plaza.Place(new Vector3(1,6,-11));
                Steps(40);
                Check("float",plaza.VerticalSpeed<0 && plaza.VerticalSpeed>=-2.61f);
            }
            if(def.id==NpcId.Reception) Check("lookout",t.position.y>4.9f && plaza.power.jump>1);
        }
        bool safeLap=true;
        var berry=npc.Actor(NpcId.Berry);
        for(int i=0;i<3000;i++)
        {
            Steps(1);
            safeLap &= Mathf.Abs(berry.position.magnitude-Island.Promenade)<.05f &&
                npc.Actor(NpcId.Grind).position.magnitude<16;
        }
        Check("promenade lap",safeLap && !berry.Lap && (berry.position-berry.def.anchor).sqrMagnitude<.01f);
        Check("normal speed",plaza.power.timer==0 && plaza.power.jump==1 && plaza.power.run==1);
        plaza.Respawn();
        var fair=plaza.fair;
        var startBlades=fair.Windmill(0).localRotation;
        Steps(12);
        Steps(120,1);
        Steps(15);
        Steps(64,0,1);
        Steps(15);
        Check("carousel prompt",fair.Prompt==RideKind.Carousel);
        plaza.Interact();
        var startRide=t.position;
        Steps(80,1,1,false,true);
        Check("windmill sails",Quaternion.Angle(startBlades,fair.Windmill(0).localRotation)>35);
        Check("pony follows track",fair.Riding==RideKind.Carousel && (t.position-startRide).magnitude>1 &&
            (t.position-fair.RiderPosition).magnitude<.01f && plaza.RollTime==0);
        yield return new WaitForEndOfFrame();
        Photograph(1320,800,"PonyRide.png");
        Steps(16,0,0,true);
        Check("pony dismount",fair.Riding==RideKind.None && plaza.player.isGrounded);
        // 绕开有碰撞体的木马中心，再转向摩天轮，验证两个设施之间可以正常通行。
        Steps(38,1);
        Steps(12);
        Steps(81,0,1);
        Steps(12);
        Steps(89,-.81f,.58f);
        Steps(15);
        Debug.Log("Wheel approach "+t.position);
        Check("wheel prompt",fair.Prompt==RideKind.Wheel);
        plaza.Interact();
        Check("low cabin",fair.Riding==RideKind.Wheel && t.position.y<1.3f);
        bool upright=true;
        for(int i=0;i<830;i++)
        {
            Steps(1);
            upright &= fair.Seat!=null && Vector3.Dot(fair.Seat.up,Vector3.up)>.999f;
        }
        Check("wheel summit",upright && t.position.y>11 && (t.position-fair.RiderPosition).magnitude<.01f);
        yield return new WaitForEndOfFrame();
        Photograph(1320,800,"WheelRide.png");
        plaza.Interact();
        Steps(16);
        Check("wheel exit",upright && fair.Riding==RideKind.None && plaza.player.isGrounded && t.position.y<.4f);
        plaza.Interact();
        Check("board again",fair.Riding==RideKind.Wheel);
        plaza.Respawn();
        Steps(15);
        Check("reset during ride",plaza.player.isGrounded && fair.Riding==RideKind.None && fair.Seat==null);
        Debug.Log("SMOKE failures "+failures);
        Application.Quit(failures);
    }
}
#endif
