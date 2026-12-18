using UnityEngine;
using static UnityEngine.Vector3;

/// <summary>协调场景中的角色、对话、临时效果和互动提示。每帧只选择一个可确认的目标。</summary>
public sealed class NpcDirector
{
    /// <summary>已创建的可交互角色总数，不含装饰性飞行精灵。</summary>
    public int count=>actors.Length;
    /// <summary>当前可交谈的最近角色编号。无可选目标时为 None。</summary>
    public NpcId prompt {get;private set;}=NpcId.None;
    /// <summary>玩家是否正在乘坐游乐设施。</summary>
    public bool Riding=>plaza.fair.Riding!=RideKind.None;
    /// <summary>当前是否有正在播放的对话。</summary>
    public bool Talking=>speaker!=null;
    /// <summary>读取指定角色已完成的完整对话次数。调用时应传入有效的角色编号。</summary>
    public int completed(NpcId id)=>Actor(id).completed;
    /// <summary>按配置编号获取角色实例，传入 None 时返回 null。</summary>
    public NpcActor Actor(NpcId id)=>id==NpcId.None?null:actors[(int)id];
    readonly Plaza plaza;
    readonly NpcActor[] actors;
    readonly NpcHud hud=new NpcHud();
    readonly AudioSource voice,music;
    readonly AudioClip hi,mid,lo;
    readonly Transform[] guests=new Transform[12];
    readonly Transform mark;
    // 预先生成星星不足时的十种提示，按当前余额直接查找。
    readonly NpcLine[][] shortage=new NpcLine[10][];
    NpcActor speaker,nearby;
    readonly Transform[] bursts=new Transform[3];
    readonly float[] burstTime=new float[3];
    float clock,concert,markTime,bumpTime;
    bool chase;

    /// <summary>验证角色表并创建角色、音效和可重复使用的互动特效。</summary>
    /// <param name="root">挂有 Plaza 组件的场景根节点。</param>
    public NpcDirector(Transform root)
    {
        plaza=root.GetComponent<Plaza>();
        if(!NpcCatalog.Validate()) throw new System.InvalidOperationException("Invalid NPC catalog");
        var group=Shapes.Pivot("Cloud folk",root,zero);
        voice=group.gameObject.AddComponent<AudioSource>();
        music=group.gameObject.AddComponent<AudioSource>();
        hi=Plaza.Tone(880,1320,.12f); mid=Plaza.Tone(520,760,.09f); lo=Plaza.Tone(300,180,.24f);
        music.clip=Chords();
        for(int i=0;i<10;i++)
            shortage[i]=new[]{new NpcLine("你有 "+i+" 颗星，集齐十颗再来许愿吧。","You have "+i+" stars. Bring ten to wish!")};
        actors=new NpcActor[NpcCatalog.All.Length];
        var shadows=new Material(Resources.Load<Shader>("SoftShadow"));
        for(int i=0;i<count;i++)
        {
            var actor=actors[i]=new NpcActor(NpcCatalog.All[i],group);
            var shade=Plaza.Shadow(shadows);
            shade.SetParent(actor.body.visual,false);
            shade.localPosition=up*.04f;
            shade.localRotation=Quaternion.Euler(90,0,0);
            shade.localScale=one*1.54f;
        }
        for(int i=0;i<bursts.Length;i++)
        {
            var fx=new Shapes();
            for(int j=0;j<6;j++)
            {
                var p=Island.Polar(60*j,.66f)+up*(j%3*.15f);
                if(i==0)
                {
                    fx.Orb(p,one*.132f,0x8ce5fa,8);
                    fx.Orb(p+new Vector3(-.043f,.066f,.095f),one*.041f,0xfff8ea,6);
                }
                else if(i==1) fx.Orb(p,new Vector3(.123f,.048f,.07f),j%2==0?0xff8297:0xfff8ea,6);
                else fx.Star(p,.143f,0xffbd2f,Quaternion.Euler(0,j*60,0));
            }
            bursts[i]=fx.Finish("Sparkles",group);
            bursts[i].gameObject.SetActive(false);
        }
        var charm=new Shapes();
        charm.Star(zero,.18f,0xffbd2f,Quaternion.identity);
        charm.Star(zero,.18f,0xffbd2f,Quaternion.Euler(0,180,0));
        mark=charm.Finish("Charm",group);
        mark.gameObject.SetActive(false);
        for(int i=0;i<guests.Length;i++) guests[i]=Guest(i,group);
        Debug.Log("NPC catalog "+count+" ok");
    }

    /// <summary>创建沿步道飞行的装饰精灵。这些精灵不参与对话目标选择。</summary>
    static Transform Guest(int index,Transform parent)
    {
        var m=new Shapes();
        int color=NpcCatalog.All[(index*7)%NpcCatalog.All.Length].accent;
        m.Orb(zero,new Vector3(.39f,.36f,.368f),color,10);
        m.Orb(up*.33f+back*.07f,new Vector3(.12f,.158f,.13f),0xffbd2f,6);
        for(int i=-1;i<=1;i+=2)
        {
            m.Orb(new Vector3(i*.13f,.02f,.348f),new Vector3(.039f,.069f,.035f),0x282348,6);
            m.Orb(new Vector3(i*.395f,.08f,0),new Vector3(.173f,.083f,.12f),0xfff8ea,6);
        }
        return m.Finish("Firefly",parent);
    }

    /// <summary>将十六个半秒音符合成为一段舞曲，使用独立音源播放，避免对话音调影响音乐。</summary>
    static AudioClip Chords()
    {
        int[] notes={0,4,7,9,12,9,7,4,2,4,7,12,9,7,4,0};
        const int beat=11025;
        var data=new float[beat*notes.Length];
        for(int n=0;n<notes.Length;n++)
        {
            float freq=261.63f*Mathf.Pow(2,notes[n]/12f);
            for(int j=0;j<beat;j++)
            {
                float a=2*Mathf.PI*j/22050,fade=1-j/(float)beat;
                data[n*beat+j]=(.09f*Mathf.Sin(freq*a)+.043f*Mathf.Sin(130.815f*a)+.034f*Mathf.Sin(196*a))*fade*fade*Mathf.Min(1,j*.01f);
            }
        }
        var clip=AudioClip.Create("Cloud dance",data.Length,1,22050,false);
        clip.SetData(data,0);
        return clip;
    }

    /// <summary>更新可见角色和特效，查找交互目标，并判定碰撞反弹和追赶奖励。</summary>
    /// <param name="dt">本帧游戏时间增量，单位为秒。</param>
    /// <param name="player">玩家的世界坐标。</param>
    public void Tick(float dt,Vector3 player)
    {
        clock+=dt;
        var dj=Actor(NpcId.Imp);
        float nearest=float.PositiveInfinity,near=4.6f*4.6f;
        nearby=null;
        for(int i=0;i<bursts.Length;i++)
        {
            if(!bursts[i].gameObject.activeSelf) continue;
            float t=(clock-burstTime[i])/(i==0?2.5f:1.25f);
            if(t>=1){ bursts[i].gameObject.SetActive(false); continue; }
            bursts[i].localScale=one*(1-t*t)*(1+2*t);
            bursts[i].rotation=Quaternion.Euler(0,t*180,0);
            bursts[i].position+=up*dt*(i==0?.85f:3.9f-7*t);
        }
        prompt=NpcId.None;
        foreach(var actor in actors)
        {
            if(!actor.visible) continue;
            // 196 是 14 米半径的平方。演奏期间只有范围内的角色参加群舞。
            actor.dancing=clock<concert && actor.sqrDistance(dj.position)<196;
            actor.Tick(dt,clock,player);
            float d=actor.sqrDistance(player);
            // nearby 用于显示远处的省略号。prompt 还要求处于角色自己的交互半径内，并且允许交谈。
            if(!actor.busy && !actor.Lap && d<near){ nearby=actor; near=d; }
            if(!Riding && !Talking && !actor.busy && !actor.Lap && d<nearest && d<=actor.def.radius*actor.def.radius)
            {
                nearest=d;
                prompt=actor.def.id;
            }
        }
        var spring=Actor(NpcId.Dong);
        if(!Riding && !Talking && spring.visible && clock>bumpTime && spring.sqrDistance(player)<.81f && plaza.BounceFrom(spring.position))
        {
            bumpTime=clock+1.5f;
            voice.pitch=1.5f;
            voice.PlayOneShot(mid,.8f);
        }
        var berry=Actor(NpcId.Berry);
        // 首次追到巡游角色时清掉追赶标记，避免每帧刷新奖励时长。
        if(chase && berry.Lap && berry.sqrDistance(player)<9)
        {
            chase=false;
            plaza.Grant(1,1.25f,0,12);
        }
        if(markTime>clock)
        {
            mark.position=player+up*2.27f;
            mark.rotation=Quaternion.Euler(0,clock*130,0);
        }
        else if(mark.gameObject.activeSelf) mark.gameObject.SetActive(false);
        for(int i=0;i<guests.Length;i++)
        {
            float angle=i*30+clock*5;
            float r=21.5f+.53f*Mathf.Sin(i*3+clock);
            var p=Island.Polar(angle,r)+up*(.88f+.21f*Mathf.Sin(clock*4+i));
            if((player-p).sqrMagnitude<3) p+=up*1.33f*(1-(player-p).sqrMagnitude/3);
            guests[i].SetPositionAndRotation(p,Quaternion.Euler(0,angle+90,12*Mathf.Sin(clock*3+i)));
        }
    }

    /// <summary>消费一次确认输入。依次处理开始交谈、补全当前句、翻页和结束对话。</summary>
    public void Interact()
    {
        if(!Talking)
        {
            if(prompt==NpcId.None || plaza.Sliding) return;
            speaker=Actor(prompt);
            speaker.Talk(false);
            // 星星不足时改用余额提示，标记为简短回复，让结算逻辑跳过扣费和祝福。
            if(speaker.def.id==NpcId.Yolk && plaza.Score<10 && !speaker.repeat)
            {
                speaker.repeat=true;
                speaker.script=shortage[plaza.Score];
            }
            voice.pitch=speaker.def.voicePitch;
            voice.PlayOneShot(hi);
        }
        else if(!hud.Revealed(speaker)) speaker.elapsed=speaker.script[speaker.line].hold;
        else if(speaker.line+1<speaker.script.Length)
        {
            speaker.Talk(true);
            voice.pitch=speaker.def.voicePitch*.98f;
            voice.PlayOneShot(mid);
        }
        else Close();
    }

    /// <summary>正常结束对话。完整对话会触发场景特效，再由角色执行自己的互动行为。</summary>
    public void Close()
    {
        if(!Talking) return;
        if(!speaker.repeat)
        {
            voice.pitch=speaker.def.voicePitch*.9f;
            voice.PlayOneShot(lo);
            int index=speaker.def.id==NpcId.Sheriff?0:speaker.def.id==NpcId.Princess?1:2;
            bursts[index].position=speaker.position+up*1.25f;
            bursts[index].gameObject.SetActive(true);
            burstTime[index]=clock;
            switch(speaker.def.id)
            {
                case NpcId.Imp: concert=clock+8; music.Play(); break;
                case NpcId.Berry: chase=true; break;
                case NpcId.Scribe: markTime=clock+15; mark.gameObject.SetActive(true); break;
            }
        }
        speaker.Act(plaza);
        speaker=null;
        prompt=NpcId.None;
    }

    /// <summary>直接退出对话并清空提示，不结算表演或奖励。</summary>
    public void Cancel()
    {
        speaker?.Cancel();
        speaker=null;
        prompt=NpcId.None;
    }

    /// <summary>取消当前对话，仅保留指定分组的角色可见并参与更新。</summary>
    public void ShowOnly(NpcKind kind)
    {
        Cancel();
        foreach(var a in actors)
        {
            a.visible=a.def.kind==kind;
            a.body.root.gameObject.SetActive(a.visible);
        }
    }

    /// <summary>优先绘制可交谈目标，没有可交谈目标时显示附近角色提示。</summary>
    public void Paint(Camera cam)=>hud.Paint(cam,speaker,Actor(prompt)??nearby,prompt!=NpcId.None,plaza.power,plaza.fair);
    /// <summary>判断界面逻辑坐标是否命中当前对话或乘坐按钮。</summary>
    public bool Hit(Vector2 point)=>hud.Hit(point);
}
