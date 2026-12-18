using UnityEngine;
using static UnityEngine.Vector3;

/// <summary>广场场景的主控制器。初始化角色、场景和交互系统，并协调输入、移动、镜头与界面的更新顺序。</summary>
public class Plaza : MonoBehaviour
{
    /// <summary>玩家初次进入和重生时的世界坐标。</summary>
    public static readonly Vector3 Spawn=new Vector3(0,.14f,-12);
    /// <summary>当前岛屿的地形、机关和收集点。</summary>
    public Island park {get;private set;}
    /// <summary>控制玩家位移和碰撞的角色控制器。乘坐设施时暂时禁用。</summary>
    public CharacterController player {get;private set;}
    /// <summary>当前可消费的星星数。兑换祝福后会减少。</summary>
    public int Score {get;private set;}
    /// <summary>玩家是否正在沿滑梯曲线移动。</summary>
    public bool Sliding=>slide>=0;
    /// <summary>玩家当前的竖直速度，向上为正，单位为世界单位每秒。</summary>
    public float VerticalSpeed=>vertical;
    /// <summary>本次翻滚的剩余秒数，归零后恢复常规移动。</summary>
    public float RollTime=>roll;
    Bunny bunny;
    PlazaInput input;
    MobileQuality quality;
    /// <summary>跟随玩家的主摄像机，也是移动端自适应画质的渲染目标。</summary>
    public Camera view {get;private set;}
    /// <summary>游乐设施及当前座位状态。</summary>
    public Fairground fair {get;private set;}
    /// <summary>负责寻找附近角色、推进对话和触发互动的管理器。</summary>
    public NpcDirector npcs {get;private set;}
    /// <summary>临时效果。jump 和 run 为倍率，fall 大于零时启用缓降，timer 为剩余秒数。</summary>
    public struct Power { public float jump,run,fall,timer; }
    /// <summary>当前生效的一组移动效果。新效果会覆盖旧效果。</summary>
    public Power power {get;private set;}=new Power{jump=1,run=1};
    Transform shadow, ballShadow;
    Transform[] stars;
    AudioSource sound;
    AudioClip hop, boing, ping, swoosh;
    // slide 小于 0 表示自由移动或乘坐设施，0 至 1 表示沿滑梯从入口到出口的进度。
    float vertical,groundGrace,jumpQueue,roll,rollCooldown,squash,slide=-1;
    float yaw,pitch=14,followY;
    Vector3 horizontal,rollDirection;
    const float TurnSpeed=45f, RollLength=.48f;
    // 只检测第 8 层的场景碰撞体，避免镜头避障和投影射线命中玩家自身。
    const int Terrain=1<<8;

    /// <summary>按依赖顺序创建岛屿、玩家、镜头、音效和交互对象，最后将玩家放到出生点。</summary>
    void Awake()
    {
        Input.multiTouchEnabled=true;
        // 触摸已由 PlazaInput 处理，关闭模拟鼠标以免一次点击触发两次动作。
        Input.simulateMouseWithTouches=false;
        QualitySettings.vSyncCount=0;
        park=new Island(transform);
        player=Shapes.Pivot("Bunny",transform,Spawn).gameObject.AddComponent<CharacterController>();
        player.center=up*.82f; player.radius=.48f; player.height=1.64f;
        player.stepOffset=.32f; player.skinWidth=.038f; player.minMoveDistance=0;
        player.gameObject.AddComponent<Kick>();
        bunny=new Bunny(player.transform);
        view=Shapes.Pivot("Follow camera",transform,zero).gameObject.AddComponent<Camera>();
        view.nearClipPlane=.08f; view.farClipPlane=140; view.fieldOfView=58;
        // 移动端按设备和帧耗时自适应。桌面端使用固定的 60 帧和 2× MSAA。
        if(Application.isMobilePlatform) quality=new MobileQuality(view);
        else
        {
            Application.targetFrameRate=60;
            QualitySettings.antiAliasing=2;
        }
        view.gameObject.AddComponent<AudioListener>();
        sound=gameObject.AddComponent<AudioSource>();
        hop=Tone(330,780,.16f); boing=Tone(220,1120,.32f);
        ping=Tone(1046,1568,.24f); swoosh=Tone(380,105,.28f);
        var soft=new Material(Resources.Load<Shader>("SoftShadow"));
        shadow=Shadow(soft); ballShadow=Shadow(soft);
        // 用贴近地面的半透明平面表现大型道具的接触阴影，节省实时阴影贴图开销。
        void Shade(Vector3 at,float x,float z)
        {
            var t=Shadow(soft);
            t.SetParent(transform,false);
            t.SetPositionAndRotation(at+up*.052f,Quaternion.Euler(90,0,0));
            t.localScale=new Vector3(x,z,1);
        }
        foreach(var pad in park.pads) Shade(pad,4.4f,4.4f);
        Shade(new Vector3(6,0,7),8.4f,8.4f);
        Shade(new Vector3(-8.5f,0,7.4f),11,9);
        Shade(new Vector3(-8.8f,0,.6f),5.6f,14);
        for(int i=0;i<12;i++) Shade(Quaternion.Euler(0,i*30+10,0)*forward*(Island.Radius-2.5f),5,4);
        stars=new Transform[park.stars.Length];
        for(int i=0;i<stars.Length;i++)
        {
            var m=new Shapes();
            m.Star(zero,.56f,0xffc326,Quaternion.identity);
            m.Star(zero,.56f,0xffc326,Quaternion.Euler(0,180,0));
            stars[i]=m.Finish("Sun token",transform,park.stars[i]);
        }
        fair=new Fairground(transform,soft);
        npcs=new NpcDirector(transform);
        input=new PlazaInput(npcs);
        Respawn();
        Debug.Log(Application.productName+" ready");
    }

    /// <summary>生成单声道短音效。频率由起始值平滑过渡到结束值，振幅逐渐衰减。</summary>
    /// <param name="low">起始频率，单位为 Hz。</param>
    /// <param name="high">结束频率，单位为 Hz。</param>
    /// <param name="length">音效时长，单位为秒。</param>
    /// <returns>采样率为 22050 Hz 的音频片段。</returns>
    public static AudioClip Tone(float low,float high,float length)
    {
        int count=(int)(22050*length);
        float[] samples=new float[count];
        float phase=0;
        for(int i=0;i<count;i++)
        {
            float t=(float)i/count;
            phase+=2*Mathf.PI*Mathf.Lerp(low,high,t)/22050;
            samples[i]=Mathf.Sin(phase)*Mathf.Min(t*30,1)*(1-t)*(1-t)*.25f;
        }
        var clip=AudioClip.Create("Chirp",count,1,22050,false);
        clip.SetData(samples,0);
        return clip;
    }

    /// <summary>创建使用共享材质的阴影平面，由调用方设置位置、朝向和尺寸。</summary>
    public static Transform Shadow(Material material)
    {
        var go=new GameObject("Shadow");
        go.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        go.AddComponent<MeshRenderer>().sharedMaterial=material;
        return go.transform;
    }

    /// <summary>向下检测地面，让阴影贴合坡面并随离地高度缩小。未命中时隐藏阴影。</summary>
    static void Project(Transform t, Vector3 from, float diameter)
    {
        bool show=Physics.Raycast(from,down,out var hit,12,Terrain);
        t.gameObject.SetActive(show);
        if(!show) return;
        t.SetPositionAndRotation(hit.point+hit.normal*.064f,Quaternion.FromToRotation(forward,hit.normal));
        t.localScale=one*diameter*Mathf.Clamp(1.1f-hit.distance*.07f,.52f,1);
    }

    /// <summary>临时禁用角色控制器，将玩家直接移至指定世界坐标。调用者负责处理速度和镜头。</summary>
    /// <param name="p">玩家根节点的目标位置。</param>
    public void Place(Vector3 p)
    {
        player.enabled=false;
        player.transform.position=p;
        player.enabled=true;
    }

    /// <summary>退出乘坐和对话，重置位置、速度与镜头。已拾取的星星和当前余额保持不变。</summary>
    public void Respawn()
    {
        fair.Reset();
        npcs.Cancel();
        input.Reset();
        Place(Spawn);
        slide=-1;
        yaw=0; pitch=14; followY=Spawn.y;
        player.transform.rotation=Quaternion.identity;
        horizontal=zero;
        vertical=roll=rollCooldown=jumpQueue=groundGrace=0;
    }

    /// <summary>按编号循环切换三组外观配色，并播放变色反馈。</summary>
    public void ChangeCoat(int number)
    {
        int color=number%3;
        bunny.Recolor(color==1?0xafffe4:color==2?0xffc5bf:0xfff8ea,
            color==1?0x855ce8:color==2?0xffbd2f:0x23bdc6);
        squash=.25f;
        sound.PlayOneShot(boing);
    }

    /// <summary>用一组新的限时移动效果覆盖现有效果。</summary>
    /// <param name="jump">起跳速度倍率。</param>
    /// <param name="run">奔跑目标速度倍率。</param>
    /// <param name="fall">大于 0 时限制最大下落速度。</param>
    /// <param name="seconds">效果持续的游戏秒数。</param>
    public void Grant(float jump,float run,float fall,float seconds)
        =>power=new Power{jump=jump,run=run,fall=fall,timer=seconds};

    /// <summary>尝试扣除指定数量的星星。</summary>
    /// <param name="amount">非负的消耗数量。</param>
    /// <returns>成功扣除时返回 true。数量为负或余额不足时不改变余额。</returns>
    public bool SpendStars(int amount)
    {
        if(amount<0 || Score<amount) return false;
        Score-=amount;
        sound.PlayOneShot(ping);
        return true;
    }

    /// <summary>从互动对象所在位置向外弹开玩家。</summary>
    /// <param name="origin">弹开效果的世界空间中心。</param>
    /// <returns>玩家正朝中心移动并触发反弹时返回 true。</returns>
    public bool BounceFrom(Vector3 origin)
    {
        var dir=Vector3.ProjectOnPlane(player.transform.position-origin,up).normalized;
        // 点积为负表示正朝中心靠近。已经远离或只是擦过时不重复施加反弹。
        if(Vector3.Dot(horizontal,dir)>=-.1f) return false;
        roll=groundGrace=0;
        horizontal=dir*7;
        vertical=9;
        return true;
    }

    float entryYaw,entryPitch;
    /// <summary>处理一次确认操作。优先下车或推进对话，满足乘坐条件后才绑定座位。</summary>
    public void Interact()
    {
        if(fair.Riding!=RideKind.None) { LeaveRide(); return; }
        if(npcs.Talking || fair.Prompt==RideKind.None)
        {
            npcs.Interact();
            if(npcs.Talking) input.Reset();
            return;
        }
        entryYaw=yaw; entryPitch=pitch;
        fair.Board(player.transform.position);
        input.Reset();
        horizontal=zero;
        vertical=roll=jumpQueue=groundGrace=squash=0;
        // 乘坐期间由座位的世界变换直接控制玩家，暂停角色控制器的碰撞修正。
        player.enabled=false;
        player.transform.SetPositionAndRotation(fair.RiderPosition,fair.RiderRotation);
        yaw=fair.CameraYaw; pitch=9; followY=fair.RiderPosition.y;
        sound.PlayOneShot(ping);
    }

    /// <summary>将玩家移至设施出口，恢复登乘前的镜头角度并清空残留输入。</summary>
    void LeaveRide()
    {
        Place(fair.Exit());
        yaw=entryYaw; pitch=entryPitch; followY=player.transform.position.y;
        player.transform.rotation=Quaternion.Euler(0,yaw,0);
        input.Reset();
        sound.PlayOneShot(hop);
    }

    /// <summary>自动化测试接管模拟时为 true，避免 Update 和测试脚本在同一帧重复推进。</summary>
    public bool PlayingTest { get; set; }
    /// <summary>先采样画质和输入，再处理退出、交互与镜头旋转，最后推进游戏逻辑。</summary>
    void Update()
    {
        quality?.Tick();
        input.uiLock=npcs.Talking;
        input.Read();
        if(PlayingTest) return;
        if(input.resetDown) Respawn();
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            if(npcs.Talking) npcs.Cancel();
            else if(fair.Riding!=RideKind.None) LeaveRide();
            else Application.Quit();
        }
        else if(input.confirmDown) Interact();
        yaw+=input.look.x;
        pitch=Mathf.Clamp(pitch-input.look.y,-8,68);
        Step(input.axes,input.jumpDown,input.rollDown,Time.deltaTime);
    }

    /// <summary>按给定输入和时间步长推进一帧。正常游戏和自动化测试共用这条更新路径。</summary>
    /// <param name="axes">相对镜头的水平移动输入，横轴控制左右，纵轴控制前后。</param>
    /// <param name="jump">本帧是否请求跳跃，乘坐时用于下车。</param>
    /// <param name="dash">本帧是否请求翻滚。</param>
    /// <param name="dt">本帧游戏时间增量，单位为秒。</param>
    public void Step(Vector2 axes,bool jump,bool dash,float dt)
    {
        if(power.timer>0)
        {
            var current=power;
            current.timer-=dt;
            power=current.timer<=0?new Power{jump=1,run=1}:current;
        }
        // 对话时屏蔽玩家主动移动，设施动画、效果倒计时和场景更新仍继续。
        if(npcs.Talking)
        {
            axes=Vector2.zero;
            jump=dash=false;
            roll=jumpQueue=0;
            horizontal=zero;
        }
        fair.Tick(dt);
        var turn=Quaternion.Euler(0,TurnSpeed*dt,0);
        park.spinner.rotation*=turn;
        if(park.ball.position.y < -7)
        {
            park.football.velocity=park.football.angularVelocity=zero;
            park.football.position=new Vector3(2.2f,1.15f,-4);
        }
        if(player.transform.position.y < -5) Respawn();
        Vector3 p=player.transform.position;
        // 只有从平台顶部进入滑梯且没有向上跳时，才接管移动。避免从下方经过时误触。
        if(!Sliding && Mathf.Abs(p.x+9)<1.37f && p.z>=4.15f && p.z<5.44f &&
            p.y>4.75f && p.y<5.28f && vertical<=0 && !jump)
        {
            slide=0; roll=0;
            sound.PlayOneShot(swoosh);
        }
        // 先更新设施再读取座位。乘坐、滑梯和自由移动在同一帧只执行一种。
        if(fair.Riding!=RideKind.None)
        {
            if(jump) LeaveRide();
            else
            {
                if(fair.Riding==RideKind.Carousel) yaw+=Fairground.SpinSpeed*dt;
                player.transform.SetPositionAndRotation(fair.RiderPosition,fair.RiderRotation);
            }
        }
        else if(Sliding) Ride(dt);
        else Move(axes,jump,dash,dt);
        npcs.Tick(dt,player.transform.position);
        // 附近有可交谈的角色时优先显示对话提示，避免同一个确认键同时触发登乘。
        fair.CheckEntry(player.transform.position,!Sliding && !npcs.Talking && npcs.prompt==NpcId.None);
        bool walking=fair.Riding==RideKind.None;
        float run=Mathf.Clamp01(horizontal.magnitude/7);
        squash=Mathf.MoveTowards(squash,0,dt*1.6f);
        bunny.Animate(run,roll>0?1-roll/RollLength:0,walking&&!player.isGrounded&&!Sliding,squash,fair.Riding==RideKind.Carousel);
        for(int i=0;i<stars.Length;i++)
        {
            var star=stars[i];
            if(!star.gameObject.activeSelf) continue;
            star.position=park.stars[i]+up*.14f*Mathf.Sin(Time.time*3+i);
            star.rotation=Quaternion.Euler(0,Time.time*95+i*48,0);
            // 用角色躯干附近的点判定拾取。比较距离平方，跳过开方计算。
            if(walking && (star.position-player.transform.position-up*.9f).sqrMagnitude<1.58f)
            {
                star.gameObject.SetActive(false);
                Score++; sound.PlayOneShot(ping);
                if(Score==stars.Length) sound.PlayOneShot(boing);
            }
        }
    }

    /// <summary>沿岛屿建模时使用的同一条曲线加速下滑，并把镜头转向出口。</summary>
    void Ride(float dt)
    {
        slide=Mathf.Min(1,slide+dt*(.53f+slide*.81f));
        var p=new Vector3(-9,Island.SlideHeight(slide)+.08f,Island.SlideStart-slide*Island.SlideLength);
        Place(p);
        player.transform.forward=back;
        yaw=Mathf.LerpAngle(yaw,180,1-Mathf.Exp(-dt*6));
        pitch=Mathf.Lerp(pitch,23,dt*6);
        horizontal=back*11;
        vertical=0;
        if(slide>=1) slide=-1;
    }

    /// <summary>将输入转换为相对镜头的移动方向，合并平台位移、翻滚、跳跃和重力后执行碰撞移动。</summary>
    void Move(Vector2 axes,bool jump,bool dash,float dt)
    {
        var t=player.transform;
        bool grounded=player.isGrounded;
        Vector3 carry=zero;
        if(grounded && Mathf.Abs(t.position.y-.5f)<.14f)
        {
            var radial=Vector3.ProjectOnPlane(t.position-park.spinner.position,up);
            if(radial.magnitude<3.46f)
            {
                var q=Quaternion.Euler(0,TurnSpeed*dt,0);
                // 角色没有挂到转盘下。用旋转前后的半径向量之差，得到本帧平台带来的位移。
                carry=q*radial-radial;
                t.rotation=q*t.rotation;
            }
        }
        var wish=Quaternion.Euler(0,yaw,0)*new Vector3(axes.x,0,axes.y);
        // 离地后仍允许约 105 毫秒内起跳，落地前最多缓存 140 毫秒的跳跃输入。
        groundGrace=grounded?.105f:groundGrace-dt;
        jumpQueue=jump?.14f:jumpQueue-dt;
        rollCooldown-=dt;
        roll=Mathf.Max(0,roll-dt);
        if(dash && rollCooldown<=0 && groundGrace>0)
        {
            rollDirection=wish.sqrMagnitude>.04f?wish.normalized:t.forward;
            roll=RollLength; rollCooldown=.82f;
            sound.PlayOneShot(swoosh);
        }
        if(roll>0) horizontal=rollDirection*12;
        else horizontal=Vector3.MoveTowards(horizontal,wish*(7.5f*power.run),dt*(grounded?43:19));
        if(horizontal.sqrMagnitude>.08f)
            t.rotation=Quaternion.Slerp(t.rotation,Quaternion.LookRotation(horizontal),1-Mathf.Exp(-dt*19));
        if(grounded && vertical<=0) vertical=-2;
        if(jumpQueue>0 && groundGrace>0)
        {
            vertical=10.5f*power.jump; jumpQueue=groundGrace=0;
            sound.PlayOneShot(hop);
        }
        vertical-=26*dt;
        if(power.fall>0) vertical=Mathf.Max(-2.6f,vertical);
        // 用预测的下一帧高度检测落入弹跳垫范围的情况，减少高速下落时漏触发。
        if(vertical<=0 && t.position.y>=-.06f && t.position.y+vertical*dt<=.37f)
        {
            foreach(var pad in park.pads)
            {
                if(Vector3.ProjectOnPlane(t.position-pad,up).sqrMagnitude>2.35f) continue;
                vertical=19.5f; groundGrace=0; squash=.25f;
                sound.PlayOneShot(boing);
                break;
            }
        }
        // carry 已是单帧位移，只有角色自身的速度需要乘以 dt。
        var flags=player.Move(carry+(horizontal+up*vertical)*dt);
        if((flags&CollisionFlags.Below)!=0 && vertical<-6) squash=.23f;
        if((flags&CollisionFlags.Above)!=0) vertical=Mathf.Min(0,vertical);
    }

    /// <summary>等本帧角色移动结束后再跟随。用球形检测把镜头拉到障碍物前方，并更新接触阴影。</summary>
    void LateUpdate()
    {
        var p=player.transform.position;
        followY=Mathf.Lerp(followY,p.y,1-Mathf.Exp(-Time.deltaTime*10));
        var target=new Vector3(p.x,followY+1.32f,p.z);
        var q=Quaternion.Euler(pitch,yaw,0);
        var dir=q*back;
        bool riding=fair.Riding!=RideKind.None;
        float distance=riding?5.1f:5.85f;
        if(riding) target=p+up*.97f;
        else if(Physics.SphereCast(target,.19f,dir,out var hit,distance,Terrain))
            distance=Mathf.Max(.36f,hit.distance-.08f);
        view.transform.SetPositionAndRotation(target+dir*distance,q);
        if(riding) shadow.gameObject.SetActive(false);
        else Project(shadow,p+up*.65f,1.72f);
        Project(ballShadow,park.ball.position,2.9f);
    }

    /// <summary>先呈现场景，再叠加操作界面和对话框，避免降分辨率时文字跟着变模糊。</summary>
    void OnGUI()
    {
        quality?.Present();
        input?.Paint(Score,stars.Length);
        npcs?.Paint(view);
    }
    /// <summary>场景销毁时释放移动端渲染纹理。</summary>
    void OnDestroy()=>quality?.Release();
    /// <summary>返回前台时重新检查渲染资源，忽略暂停期间的帧耗时。</summary>
    void OnApplicationPause(bool paused){if(!paused)quality?.Resume();}
    /// <summary>失去焦点时清除输入，避免未收到抬手事件导致持续移动。</summary>
    void OnApplicationFocus(bool focus){if(!focus)input?.Reset();}
}
