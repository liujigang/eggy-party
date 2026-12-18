using UnityEngine;
using static UnityEngine.Vector3;
using static NpcId;

/// <summary>创建角色的身体和可独立摆动的双手。模型朝向局部正 Z 轴。</summary>
public sealed class NpcBody
{
    const int White=0xfff8ea,Ink=0x282348,Gold=0xffbd2f,Red=0xff5667,Pink=0xff91ba,Blue=0x2983eb;
    /// <summary>root 负责巡逻与朝向，visual 负责玩家靠近时的视觉避让。</summary>
    public readonly Transform root,visual;
    readonly Transform figure,leftPaw,rightPaw;
    readonly NpcDef d;
    readonly float phase;
    readonly Shapes model=new Shapes(),tool=new Shapes();

    /// <summary>按角色配置合并身体和装饰网格，并为左右手保留独立旋转节点。</summary>
    public NpcBody(NpcDef def,Transform parent)
    {
        d=def;
        phase=(int)d.id*2.39f;
        root=Shapes.Pivot(d.nameEn,parent,d.anchor);
        visual=Shapes.Pivot("Pose",root,zero);
        root.rotation=Quaternion.Euler(0,d.yaw,0);
        // 先叠出双色身体轮廓，再添加眼睛、鞋子和角色专属装饰。
        Orb(0,.12f,0,.57f,.55f,.52f,d.body,16);
        Orb(0,-.29f,0,.44f,.34f,.405f,d.accent,12);
        Orb(0,-.29f,.22f,.32f,.26f,.20f,White);
        for(int i=-1;i<=1;i+=2)
        {
            Orb(i*.2f,-.604f,.1f,.166f,.125f,.223f,d.shoe);
            Orb(i*.192f,.12f,.493f,.054f,.099f,.034f,d.body==Ink?Gold:Ink);
            Orb(i*.191f,.16f,.526f,.018f,.02f,.015f,White,6);
            Orb(i*.315f,.024f,.422f,.072f,.036f,.024f,Pink,6);
        }
        Orb(0,.008f,.515f,.045f,.03f,.019f,Ink,6);
        Accessories();
        figure=model.Finish("Sprite",visual);
        var paw=new Shapes();
        paw.Orb(down*.16f,one*.139f,d.body,8);
        tool.Orb(down*.16f,one*.139f,d.body,8);
        leftPaw=paw.Finish("Left",figure,new Vector3(-.476f,-.142f,0));
        rightPaw=tool.Finish("Right",figure,new Vector3(.476f,-.142f,0));
        Pose(d.pose,0,0,false,false,0);
    }

    /// <summary>在身体局部坐标系中添加一个椭球，后三个尺寸为各轴半径。</summary>
    void Orb(float x,float y,float z,float a,float b,float c,int color,int n=8)
        =>model.Orb(new Vector3(x,y,z),new Vector3(a,b,c),color,n);

    /// <summary>在给定高度添加圆形帽檐。</summary>
    void Hat(float h,float r,int color)=>model.Disc(up*h,r,.104f,color,.04f,14);
    /// <summary>在衣服或配件上添加星形徽章。</summary>
    void Badge(Vector3 p,float radius,int color)=>model.Star(p,radius,color,Quaternion.identity);

    /// <summary>用两个镜片和中间连接件组成眼镜。</summary>
    void Glasses()
    {
        for(int i=-1;i<=1;i+=2)
            model.Box(new Vector3(.19f*i,.13f,.542f),new Vector3(.332f,.207f,.08f),Ink,Quaternion.Euler(0,i*9,0));
        model.Box(new Vector3(0,.13f,.55f),new Vector3(.18f,.041f,.06f),Ink);
    }

    /// <summary>按角色编号选择头饰、服装细节和手持物。手持物合入右手网格，随手臂摆动。</summary>
    void Accessories()
    {
        var grip=new Vector3(.04f,-.15f,.13f);
        switch(d.id)
        {
            case Doctor:
                Hat(.43f,.51f,d.accent);
                model.Disc(new Vector3(0,.44f,.49f),.139f,.065f,Blue,.02f,12,Quaternion.Euler(90,0,0));
                Orb(0,.44f,.525f,.107f,.107f,.022f,White);
                for(int k=-1;k<=1;k+=2)
                    tool.Bar(grip+right*k*.105f,grip+up*.46f-right*k*.095f,.027f,Blue,6);
                tool.Orb(grip+up*.19f,one*.065f,Gold,8);
                break;
            case Trend:
                Glasses();
                Orb(0,.25f,-.19f,.61f,.55f,.5f,d.accent,12);
                for(int k=-1;k<=1;k+=2)
                    Orb(.56f*k,.13f,0,.13f,.22f,.218f,Blue);
                Badge(new Vector3(0,.55f,.37f),.128f,White);
                break;
            case Grind:
                Hat(.42f,.596f,Gold);
                Orb(0,.47f,0,.493f,.303f,.477f,Gold,12);
                model.Box(new Vector3(0,-.29f,.554f),new Vector3(.627f,.42f,.4f),0xd28859);
                model.Box(new Vector3(0,-.29f,.554f),new Vector3(.10f,.432f,.412f),White);
                break;
            case Imp:
                for(int k=-1;k<=1;k+=2)
                    model.Bar(new Vector3(.27f*k,.51f,0),new Vector3(.5f*k,.811f,0),.102f,Red,8);
                model.Box(new Vector3(0,-.28f,.53f),new Vector3(1.16f,.16f,.42f),Ink);
                for(int k=-1;k<=1;k+=2)
                    model.Disc(new Vector3(k*.29f,-.19f,.55f),.18f,.044f,Pink,.01f,10);
                break;
            case Grandpa:
                Hat(.486f,.74f,Gold);
                Orb(0,.56f,0,.42f,.21f,.426f,Gold,12);
                Orb(0,-.02f,.515f,.22f,.092f,.07f,White);
                tool.Bar(grip-down*.71f,grip+down*.31f,.041f,0xd28859,8);
                tool.Box(grip+up*.71f,new Vector3(.26f,.13f,.08f),Ink);
                break;
            case Yolk:
                Hat(.615f,.333f,Red);
                Badge(new Vector3(0,.78f,.16f),.26f,Gold);
                for(int k=-1;k<=1;k+=2)
                    Orb(k*.57f,.08f,-.22f,.273f,.165f,.1f,White);
                break;
            case Rapper:
                Hat(.461f,.52f,Red);
                Orb(0,.54f,0,.441f,.202f,.447f,Red);
                for(int i=-4;i<=4;i++) Orb(i*.079f,-.304f+i*i*.009f,.41f,.05f,.05f,.05f,Gold,6);
                tool.Bar(grip,grip+up*.34f,.05f,Ink,8);
                tool.Orb(grip+up*.37f,one*.106f,Gold,8);
                break;
            case Duelist:
                Hat(.365f,.533f,White);
                model.Box(new Vector3(0,-.264f,-.39f),new Vector3(.81f,.78f,.1f),Red,Quaternion.Euler(20,0,0));
                Badge(new Vector3(0,.4f,.526f),.105f,Blue);
                break;
            case Lion:
                for(int k=-1;k<=1;k+=2)
                {
                    Orb(k*.285f,.493f,.284f,.232f,.212f,.211f,White);
                    Orb(k*.285f,.493f,.461f,.132f,.132f,.066f,Ink);
                    Badge(new Vector3(k*.285f,.493f,.54f),.111f,Gold);
                    Orb(k*.51f,.224f,0,.184f,.214f,.172f,Gold);
                }
                Orb(0,.69f,.254f,.138f,.138f,.138f,Gold);
                break;
            case Princess:
                Hat(-.413f,.558f,White); Hat(-.33f,.502f,Pink);
                Orb(-.184f,.632f,0,.2f,.139f,.124f,Red);
                Orb(.184f,.632f,0,.2f,.139f,.124f,Red);
                Badge(new Vector3(0,.69f,.124f),.169f,Gold);
                break;
            case Tycoon:
                Glasses();
                for(int k=-1;k<=1;k+=2) Orb(k*.1f,-.16f,.47f,.122f,.1f,.08f,Red);
                for(int i=0;i<3;i++) tool.Disc(grip+up*(i*.073f),.14f,.069f,Gold,.014f,10);
                break;
            case Sheriff:
                Hat(.43f,.552f,Ink);
                Orb(0,.512f,0,.545f,.252f,.48f,Blue,12);
                Badge(new Vector3(0,.55f,.47f),.177f,Gold);
                tool.Orb(grip+up*.19f,one*.144f,0x8fb6ff,10);
                break;
            case Reception:
                Hat(.47f,.514f,White);
                model.Bar(up*.55f,up*.925f,.034f,Blue,8);
                Orb(0,.927f,0,.118f,.119f,.117f,Red);
                Badge(new Vector3(0,-.275f,.43f),.16f,Gold);
                break;
            case Balloon:
                Hat(.45f,.493f,Red);
                for(int i=0;i<5;i++)
                {
                    var p=new Vector3(.49f+i%3*.296f,1.13f+i/3*.416f,-.24f+i*.112f);
                    model.Bar(new Vector3(.5f,-.2f,0),p,.013f,Ink,5);
                    Orb(p.x,p.y,p.z,.236f,.304f,.237f,new[]{Gold,Blue,Red,Pink,0x56de87}[i],10);
                }
                break;
            case Scribe:
                tool.Bar(grip-up*.25f,grip+up*.76f,.046f,Gold,8);
                tool.Orb(grip+up*.85f,new Vector3(.079f,.18f,.077f),Ink,8);
                Hat(.49f,.5f,White);
                Orb(0,.67f,0,.21f,.231f,.21f,Ink);
                break;
            case Dong:
                for(int k=-1;k<=1;k+=2)
                {
                    Orb(k*.512f,.33f,0,.26f,.27f,.229f,Pink);
                    Orb(k*.559f,.34f,.15f,.158f,.163f,.09f,White);
                    Orb(k*.556f,.34f,.224f,.074f,.073f,.039f,Pink);
                }
                Orb(0,-.236f,.44f,.143f,.145f,.129f,Gold);
                break;
            case Berry:
                for(int i=0;i<5;i++)
                    model.Orb(up*.609f+Island.Polar(i*72,.217f),new Vector3(.129f,.077f,.247f),d.accent,8,Quaternion.Euler(0,i*72,0));
                for(int i=-2;i<=2;i++) Orb(.1f*i,-.289f,.42f,.026f,.047f,.026f,Gold,6);
                model.Bar(up*.61f,up*.846f+right*.116f,.045f,d.accent,7);
                break;
        }
    }

    /// <summary>将基础姿态与行走、对话和互动动作叠加到身体和双手。</summary>
    /// <param name="pose">本帧的基础动作。</param>
    /// <param name="clock">共享动画时间，单位为秒。</param>
    /// <param name="glance">看向玩家的水平偏转角度。</param>
    /// <param name="talking">是否正在交谈。</param>
    /// <param name="walking">角色的逻辑位置是否发生移动。</param>
    /// <param name="action">互动表演的剩余秒数。</param>
    public void Pose(NpcPose pose,float clock,float glance,bool talking,bool walking,float action)
    {
        // 每个角色用不同的相位错开动作，避免所有角色同时起伏。
        float t=clock+phase,beat=Mathf.Sin(t*6),a=20,b=20,tilt=0,lean=0;
        float y=.753f+.021f*Mathf.Sin(t*2.7f);
        switch(pose)
        {
            case NpcPose.Dance:
                tilt=beat*10; a=70+beat*54; b=70-beat*54; y+=Mathf.Abs(beat)*.12f; break;
            case NpcPose.Work:
                lean=9; a=32+beat*24; b=32-beat*24; break;
            case NpcPose.Conduct:
                a=50+beat*29; b=109+Mathf.Cos(t*3)*32; break;
            case NpcPose.Sweep:
                b=55+Mathf.Sin(t*3)*38; tilt=beat*3; break;
            case NpcPose.Music:
                tilt=beat*5; a=36+Mathf.Sin(t*12)*16; b=67-a; break;
            case NpcPose.Guard:
                a=b=45; tilt=3*Mathf.Sin(t*2); break;
            case NpcPose.Sit:
                lean=-7; a=b=10; break;
            case NpcPose.Stand:
                if(t%9<1.4f) a=95+beat*20; break;
        }
        if(walking){ y+=Mathf.Abs(beat)*.115f; tilt=beat*8; }
        if(talking){ lean+=Mathf.Sin(t*9)*5; b=65+beat*19; }
        if(action>0){ y+=Mathf.Abs(beat)*.18f; b=112+beat*22; }
        figure.localPosition=up*y;
        figure.localRotation=Quaternion.Euler(lean,glance,tilt);
        leftPaw.localRotation=Quaternion.Euler(-21,0,-a);
        rightPaw.localRotation=Quaternion.Euler(-21,0,b);
    }
}
