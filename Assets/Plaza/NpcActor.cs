using UnityEngine;
using static UnityEngine.Vector3;

/// <summary>维护一个角色的交互状态、移动路线和冷却计时，将表现交给 NpcBody。</summary>
public sealed class NpcActor
{
    /// <summary>角色的静态外观和行为配置。</summary>
    public NpcDef def {get;}
    /// <summary>用于巡逻和距离判断的逻辑位置。</summary>
    public Vector3 position=>body.root.position;
    /// <summary>包含避让偏移的头顶位置，用于定位对话提示。</summary>
    public Vector3 head=>body.visual.position+up*1.62f;
    /// <summary>正在交谈或表演时为 true。冷却期间仍可触发简短回复。</summary>
    public bool busy=>state==NpcState.Talk || state==NpcState.Act;
    /// <summary>角色当前的交互状态。</summary>
    public NpcState state {get;private set;}
    /// <summary>本帧用于驱动模型的动作。</summary>
    public NpcPose pose {get;private set;}
    /// <summary>完整对话的完成次数，不计取消和重复回复。</summary>
    public int completed {get;private set;}
    internal readonly NpcBody body;
    internal bool dancing,visible=true;
    internal float elapsed;
    internal int line;
    internal NpcLine[] script;
    /// <summary>为 true 时只播放提示性对白，不重复发放奖励。</summary>
    internal bool repeat;
    /// <summary>角色是否还在执行绕岛一圈的移动。</summary>
    internal bool Lap=>lap>0;
    readonly Vector3[] stops;
    readonly Quaternion home;
    float clock,until,actEnd,rest,lap,glance;
    int stop=1;

    /// <summary>创建角色模型并记录初始朝向。需要巡逻的角色另行设置停靠点。</summary>
    public NpcActor(NpcDef def,Transform parent)
    {
        this.def=def;
        body=new NpcBody(def,parent);
        home=body.root.rotation;
        if(def.id==NpcId.Grind)
            stops=new[]{def.anchor,new Vector3(11.2f,.04f,-10.4f),new Vector3(6.4f,.04f,-10)};
    }

    /// <summary>计算角色到给定世界坐标的距离平方。与半径比较时，半径也要取平方。</summary>
    public float sqrDistance(Vector3 p)=>(position-p).sqrMagnitude;

    /// <summary>开始一段对话或切换到下一句，并重新开始逐字显示。</summary>
    /// <param name="confirm">false 表示开始对话，true 表示已确认还有下一句并继续播放。</param>
    public void Talk(bool confirm)
    {
        if(!confirm)
        {
            repeat=clock<until;
            script=repeat?def.repeat:def.lines;
            state=NpcState.Talk;
            line=0;
        }
        else line++;
        elapsed=0;
    }

    /// <summary>取消当前交谈并恢复到冷却或待机状态，不触发奖励。</summary>
    internal void Cancel()
    {
        state=clock<until?NpcState.Cool:NpcState.Idle;
    }

    /// <summary>结算完整对话，启动表演和冷却，并根据角色配置改变玩家或场景状态。</summary>
    /// <param name="plaza">接收移动增益、换色、传送等效果的广场控制器。</param>
    public void Act(Plaza plaza)
    {
        if(state!=NpcState.Talk) return;
        // 冷却回复和星星不足的提示共用这条路径，避免重复扣费或发放效果。
        if(repeat){ Cancel(); return; }
        completed++;
        state=NpcState.Act;
        actEnd=clock+(def.id==NpcId.Lion?6f:1.7f);
        until=clock+def.cooldown;
        switch(def.act)
        {
            case NpcAct.Recolor: plaza.ChangeCoat(completed); break;
            case NpcAct.Boost:
                if(def.id==NpcId.Balloon) plaza.Grant(1,1,1,8);
                else if(plaza.SpendStars(10))
                {
                    int gift=(completed+(int)(clock*10))%3;
                    plaza.Grant(gift==0?1.2f:1,gift==1?1.25f:1,gift==2?1:0,12);
                }
                break;
            case NpcAct.Roam:
                if(def.id==NpcId.Grind) plaza.Grant(1.06f,1,0,10);
                else lap=2*Mathf.PI;
                break;
            case NpcAct.Music: plaza.Grant(1,1.05f,0,8); break;
            case NpcAct.Warp:
                if(plaza.player.transform.position.y<4.9f) plaza.Place(new Vector3(-10.4f,5.06f,7.4f));
                else plaza.Grant(1.16f,1,0,8);
                break;
            case NpcAct.Emote:
                switch(def.id)
                {
                    case NpcId.Duelist:
                        var ball=plaza.park.football;
                        var dir=ProjectOnPlane(plaza.player.transform.position-ball.position,up).normalized;
                        ball.velocity=dir*11+up*5;
                        plaza.Grant(1.1f,1.08f,0,10);
                        break;
                    case NpcId.Trend: plaza.Grant(1,1.12f,0,8); break;
                    case NpcId.Grandpa: plaza.Grant(1.14f,1,0,9); break;
                    case NpcId.Sheriff: plaza.Grant(1.05f,1,0,10); break;
                }
                break;
// 碰撞反弹由 NpcDirector 在每帧检测，无需先完成对话。
            case NpcAct.Kick:
            case NpcAct.Lines: break;
        }
    }

    /// <summary>按角色类型更新送货路线、环岛巡游或表演时的绕圈位置。</summary>
    void Travel(float dt)
    {
        if(stops!=null && clock>=rest && !busy)
        {
            body.root.position=MoveTowards(position,stops[stop],1.35f*dt);
            if(position==stops[stop]){stop=(stop+1)%stops.Length; rest=clock+2.4f;}
        }
        if(lap>0)
        {
            // lap 保存剩余弧度。线速度除以步道半径得到角速度，使巡游速度与半径无关。
            lap=Mathf.Max(0,lap-dt*3.2f/Island.Promenade);
            body.root.position=Island.Polar(90-lap*Mathf.Rad2Deg,Island.Promenade)+up*.04f;
            if(lap==0){ body.root.position=def.anchor; until=clock+20; }
        }
        if(def.id==NpcId.Lion && state==NpcState.Act)
        {
            float angle=Mathf.Clamp01(1-(actEnd-clock)/6)*360;
            body.root.position=def.anchor+Island.Polar(angle,2.6f)-forward*2.6f;
        }
    }

    /// <summary>推进角色状态，计算避让与注视方向，再将最终姿态交给模型。</summary>
    /// <param name="dt">本帧经过的秒数。</param>
    /// <param name="clock">角色管理器共享的累计时间，单位为秒。</param>
    /// <param name="player">玩家的世界坐标。</param>
    public void Tick(float dt,float clock,Vector3 player)
    {
        this.clock=clock;
        var old=position;
        Travel(dt);
        var towards=player-position;
        float distance=towards.magnitude;
        if(state==NpcState.Talk) elapsed+=dt;
        else if(state==NpcState.Act && clock>=actEnd) state=NpcState.Cool;
        else if(state==NpcState.Cool && clock>=until && !Lap) state=NpcState.Idle;
        // 进入注意状态和离开状态采用不同距离，避免玩家在边界附近时频繁转身。
        else if(state==NpcState.Idle && distance<def.radius+1.3f) state=NpcState.Notice;
        else if(state==NpcState.Notice && distance>def.radius+2.6f) state=NpcState.Idle;

        // 只让模型侧移，保持逻辑位置不变，避免避让动作影响巡逻路线和交互距离。
        var separation=ProjectOnPlane(towards,up);
        float clearance=Mathf.Max(0,1.16f-separation.magnitude);
        var offset=Mathf.Abs(towards.y)<1.5f && clearance>0
            ? (separation.sqrMagnitude<.0001f?right:-separation.normalized)*clearance : zero;
        body.visual.position=position+offset;
        var heading=ProjectOnPlane(position-old,up);
        bool walking=heading.sqrMagnitude>.000001f;
        bool notice=state==NpcState.Notice || state==NpcState.Talk || distance<def.radius;
        if(notice && !Lap) heading=ProjectOnPlane(towards-offset,up);
        var rotation=heading.sqrMagnitude>.000001f?Quaternion.LookRotation(heading):home;
        body.root.rotation=Quaternion.Slerp(body.root.rotation,rotation,1-Mathf.Exp(-dt*9));
        float angle=notice?Mathf.Clamp(SignedAngle(body.root.forward,towards,up),-35,35):0;
        glance=Mathf.Lerp(glance,angle,dt*8);
        pose=dancing?NpcPose.Dance:walking?NpcPose.Work:def.pose;
        body.Pose(pose,clock,glance,state==NpcState.Talk,walking,Mathf.Max(0,actEnd-clock));
    }
}
