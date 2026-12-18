using UnityEngine;
using static UnityEngine.Vector3;

/// <summary>玩家可以乘坐的设施。None 表示当前没有设施。</summary>
public enum RideKind { None,Carousel,Wheel }

/// <summary>管理游乐设施的固定碰撞体和活动模型。每帧先更新座位，再由玩家读取座位的世界姿态。</summary>
public sealed class Fairground
{
    const int Cream=0xfff8ea,Gold=0xffbf34,Coral=0xff586c,Aqua=0x19c7cf,
        Blue=0x2983eb,Plum=0x855ce8,Pink=0xff91ba,Ink=0x282348;
    const float Track=2.72f,WheelRadius=5.56f;
    static readonly int[] colors={Coral,Gold,Aqua,Blue,Plum,Pink};
    /// <summary>旋转木马底座中心的世界坐标。</summary>
    public static readonly Vector3 Roundabout=new Vector3(15,0,0);
    /// <summary>摩天轮底座中心的世界坐标。</summary>
    public static readonly Vector3 WheelBase=new Vector3(11.8f,0,14.5f);
    static readonly Quaternion Facing=Quaternion.Euler(0,25,0);
    /// <summary>摩天轮入口和下车点的水平位置。</summary>
    public static readonly Vector3 WheelEntry=WheelBase+Facing*back*2.57f;
    /// <summary>木马转盘和乘坐镜头共同使用的角速度，单位为度每秒。</summary>
    public const float SpinSpeed=24;
    const float CabinDepth=1.42f,AxleHeight=1.05f;
    readonly Transform[] blades=new Transform[3],horses=new Transform[6],cars=new Transform[10];
    readonly Transform carousel,rotor;
    readonly Transform root;
    Transform seat;
    float clock;
    /// <summary>玩家正在乘坐的设施。</summary>
    public RideKind Riding {get;private set;}
    /// <summary>当前允许登乘并显示提示的设施。</summary>
    public RideKind Prompt {get;private set;}
    /// <summary>已选中的木马或座舱。下车后为空。</summary>
    public Transform Seat=>seat;
    /// <summary>当前座位上的玩家根节点位置，含座面高度修正。仅在乘坐时读取。</summary>
    public Vector3 RiderPosition=>seat.position+up*(Riding==RideKind.Carousel?.282f:.235f);
    /// <summary>登乘时的镜头水平角度。木马随座位朝向变化，摩天轮使用固定视角。</summary>
    public float CameraYaw=>Riding==RideKind.Carousel?seat.eulerAngles.y+90:55;
    /// <summary>玩家在当前座位上应采用的世界旋转。</summary>
    public Quaternion RiderRotation=>Riding==RideKind.Carousel?seat.rotation:Facing*Quaternion.Euler(0,180,0);
    /// <summary>按从 0 开始的编号获取风车的叶片转轴。</summary>
    public Transform Windmill(int i)=>blades[i];

    /// <summary>创建风车、旋转木马、摩天轮及底部阴影，并计算初始座位位置。</summary>
    public Fairground(Transform parent, Material shade)
    {
        root=Shapes.Pivot("Sky fair",parent,zero);
        var mills=new[]{new Vector3(-7,0,28.3f),new Vector3(-28,0,-4),new Vector3(13,0,-26)};
        for(int i=0;i<mills.Length;i++)
        {
            blades[i]=Mill(mills[i],colors[i*2]);
            Shade(mills[i],5.6f,shade);
        }
        carousel=BuildCarousel();
        rotor=BuildWheel();
        Shade(Roundabout,10,shade);
        Shade(WheelBase,7,shade);
        Tick(0);
    }

    /// <summary>在设施底部放置共用材质的接触阴影。</summary>
    void Shade(Vector3 at,float diameter,Material mat)
    {
        var shadow=Plaza.Shadow(mat);
        shadow.SetParent(root,false);
        shadow.SetPositionAndRotation(at+up*.045f,Quaternion.Euler(90,0,0));
        shadow.localScale=one*diameter;
    }

    /// <summary>用第 8 层的胶囊碰撞体近似固定立柱，便于角色碰撞和镜头避障。</summary>
    static void Column(Transform anchor,float radius,float height)
    {
        anchor.gameObject.layer=8;
        var c=anchor.gameObject.AddComponent<CapsuleCollider>();
        c.radius=radius; c.height=height; c.center=up*(height*.5f);
    }

    /// <summary>创建风车固定部分，返回可独立旋转的风叶节点。</summary>
    Transform Mill(Vector3 at,int paint)
    {
        var wall=new Shapes();
        wall.Disc(up*.24f,1.69f,.46f,paint,.11f);
        wall.Disc(up*3,1.39f,5.8f,Cream,.17f);
        wall.Disc(up*5.68f,1.65f,.28f,Gold);
        wall.Orb(up*5.94f,new Vector3(1.75f,1.63f,1.75f),paint,24);
        wall.Orb(up*7.68f,one*.26f,Gold);
        for(int j=0;j<8;j++)
        {
            var q=Quaternion.Euler(0,j*45,0);
            var p=q*forward*1.354f;
            wall.Orb(p+up*3.58f,new Vector3(.29f,.47f,.102f),Blue,12,q);
            wall.Box(p*1.071f+up*3.58f,new Vector3(.53f,.072f,.07f),Cream,q);
            wall.Box(p*1.071f+up*3.58f,new Vector3(.063f,.81f,.08f),Cream,q);
        }
        wall.Box(forward*1.36f+up*1.07f,new Vector3(1.06f,1.72f,.18f),paint);
        wall.Orb(forward*1.36f+up*1.92f,new Vector3(.53f,.48f,.09f),paint);
        wall.Orb(forward*1.5f+up*1.14f+right*.28f,one*.094f,Gold);
        wall.Bar(up*5.58f,up*5.58f+forward*2.11f,.217f,Gold);
        var tower=wall.Finish("Windmill",root,at);
        tower.rotation=Quaternion.LookRotation(-at);
        Column(tower,1.42f,7.54f);
        var sails=new Shapes();
        for(int k=0;k<4;k++)
        {
            var q=Quaternion.Euler(0,0,k*90);
            sails.Bar(zero,q*up*3.71f,.087f,Gold,8);
            for(int j=0;j<4;j++)
            {
                float width=.42f+j*.16f;
                sails.Box(q*new Vector3(width*.47f,.99f+.71f*j,0),
                    new Vector3(width,.702f,.112f),j==2?paint:Cream,q);
            }
            sails.Orb(q*up*3.74f,one*.147f,paint,10);
        }
        sails.Orb(zero,one*.47f,paint,16);
        sails.Star(forward*.446f,.326f,Gold,Quaternion.identity);
        return sails.Finish("Sails",tower,up*5.58f+forward*2.05f);
    }

    /// <summary>生成固定平台并让碰撞体复用显示网格。</summary>
    Transform Platform(Shapes mesh,string name,Vector3 origin)
    {
        var floor=mesh.Finish(name,root,origin,readable:true);
        floor.gameObject.layer=8;
        floor.gameObject.AddComponent<MeshCollider>().sharedMesh=floor.GetComponent<MeshFilter>().sharedMesh;
        return floor;
    }

    /// <summary>构建固定底座和旋转甲板，保存每匹木马的独立座位节点。</summary>
    Transform BuildCarousel()
    {
        var plinth=new Shapes();
        plinth.Disc(up*.124f,3.94f,.276f,Coral,.073f,64);
        var baseTransform=Platform(plinth,"Merry-go-round",Roundabout);
        var deck=new Shapes();
        deck.Disc(up*.259f,3.91f,.065f,Gold,.03f,56);
        deck.Disc(up*.292f,3.68f,.038f,Cream,.017f,56);
        deck.Disc(up*2.34f,.69f,4.1f,Aqua,.14f,24);
        deck.Disc(up*.62f,.97f,.69f,Gold,.07f,24);
        deck.Disc(up*4.37f,4.09f,.22f,Gold,.08f,56);
        deck.Disc(up*4.18f,4.05f,.213f,Coral,.08f,56);
        for(int i=0;i<24;i++)
        {
            int tint=i%2==0?Coral:Cream;
            float angle=i*15;
            var q=Quaternion.Euler(0,angle+7.5f,0);
            var rim=up*4.48f;
            var a=rim+Island.Polar(angle,4.1f);
            var b=rim+Island.Polar(angle+15,4.1f);
            deck.Triangle(up*6.47f,a,b,tint);
            deck.Orb(q*forward*3.98f+up*4.22f,new Vector3(.565f,.394f,.194f),tint,12,q);
            deck.Orb(q*forward*4.165f+up*4.2f,one*.098f,Gold,8);
            deck.Orb(q*forward*3.937f+up*.15f,one*.078f,Cream,8);
        }
        deck.Bar(up*6.34f,up*7.45f,.065f,Gold);
        deck.Orb(up*6.38f,one*.27f,Gold);
        deck.Orb(up*7.48f,one*.144f,Gold);
        deck.Box(new Vector3(.58f,7,0),new Vector3(1.12f,.594f,.06f),Aqua);
        for(int k=0;k<2;k++)
            deck.Star(new Vector3(.53f,7,.04f*(1-2*k)),.264f,Gold,Quaternion.Euler(0,180*k,0));
        for(int i=0;i<horses.Length;i++)
        {
            var q=Quaternion.Euler(0,i*60,0);
            var pole=q*new Vector3(-.76f,0,Track);
            deck.Bar(pole+up*.32f,pole+up*4.41f,.056f,Gold,8);
            deck.Orb(pole+up*3.83f,one*.131f,Gold,10);
        }
        var platformTop=deck.Finish("Striped canopy",baseTransform);
        Column(Shapes.Pivot("Hub",baseTransform,zero),.78f,4.52f);
        for(int i=0;i<horses.Length;i++)
        {
            horses[i]=Horse(colors[i],i%2==0?Cream:0xffe1bd).Finish("Pony",platformTop);
            horses[i].localRotation=Quaternion.Euler(0,i*60+90,0);
        }
        return platformTop;
    }

    /// <summary>按鬃毛和身体配色生成木马网格。</summary>
    static Shapes Horse(int mane,int coat)
    {
        var h=new Shapes();
        h.Orb(zero,new Vector3(.382f,.38f,.78f),coat,16);
        h.Orb(new Vector3(0,.27f,-.1f),new Vector3(.401f,.136f,.364f),mane,14);
        h.Orb(new Vector3(0,.35f,.565f),new Vector3(.302f,.55f,.276f),coat,12,Quaternion.Euler(22,0,0));
        h.Orb(new Vector3(0,.725f,.755f),new Vector3(.325f,.335f,.43f),coat,16);
        h.Orb(new Vector3(0,.615f,1.045f),new Vector3(.277f,.211f,.26f),0xffbdaf,12);
        for(int j=0;j<4;j++)
        {
            h.Orb(new Vector3(0,.98f-j*.179f,.609f-j*.096f),new Vector3(.209f,.179f,.205f),mane,10);
            h.Orb(new Vector3(0,.04f-j*.119f,-.68f-.121f*j),one*(.166f+.021f*j),mane,10);
        }
        for(int k=-1;k<=1;k+=2)
        {
            h.Orb(new Vector3(.183f*k,1.027f,.79f),new Vector3(.087f,.202f,.091f),coat,10,Quaternion.Euler(7,0,-k*16));
            h.Orb(new Vector3(.306f*k,.795f,.863f),new Vector3(.038f,.08f,.059f),Ink,10);
            h.Orb(new Vector3(.102f*k,.683f,1.282f),one*.026f,Ink,8);
            h.Star(new Vector3(.39f*k,.02f,0),.172f,Gold,Quaternion.Euler(0,k*90,0));
            for(int j=-1;j<=1;j+=2)
            {
                var hip=new Vector3(k*.19f,-.126f,j*.434f);
                var knee=hip+new Vector3(0,-.234f,.163f*j+.13f*k);
                var hoof=knee+new Vector3(0,-.209f,-.116f);
                h.Bar(hip,knee,.108f,coat,8);
                h.Bar(knee,hoof,.1f,coat,8);
                h.Orb(knee,one*.112f,coat,8);
                h.Orb(hoof,new Vector3(.121f,.127f,.164f),mane,10);
            }
        }
        return h;
    }

    /// <summary>构建摩天轮支架、轮盘和座舱，返回驱动整圈座舱的转轴。</summary>
    Transform BuildWheel()
    {
        var support=new Shapes();
        support.Disc(up*.068f,3.52f,.161f,Aqua,.05f,40);
        support.Disc(up*.164f,3.34f,.088f,Cream,.04f,40);
        Platform(support,"Wheel platform",WheelBase);
        support=new Shapes();
        var hub=up*7.25f;
        for(int k=-1;k<=1;k+=2)
        {
            var basePoint=right*k*3.03f;
            support.Bar(basePoint,hub,.235f,Blue);
            support.Disc(basePoint+up*.26f,.59f,.5f,Gold);
        }
        support.Bar(hub+back*1.8f,hub+forward*.6f,.325f,Gold);
        var tower=support.Finish("Sky wheel",root,WheelBase);
        tower.rotation=Facing;
        for(int k=-1;k<=1;k+=2)
        {
            var brace=Shapes.Pivot("Support",tower,right*(k*3.03f));
            Column(brace,.275f,7.86f);
            brace.localRotation=Quaternion.FromToRotation(up,hub-brace.localPosition);
        }
        var rim=new Shapes();
        for(int i=0;i<50;i++)
        {
            var q=Quaternion.Euler(0,0,i*7.2f);
            var next=Quaternion.Euler(0,0,(i+1)*7.2f);
            rim.Bar(q*up*WheelRadius,next*up*WheelRadius,.128f,Gold,8);
            rim.Bar(q*up*4.88f,next*up*4.88f,.074f,Cream,8);
            rim.Orb(q*up*WheelRadius,one*.172f,Cream,8);
            if(i%5==0)
            {
                rim.Bar(zero,q*up*WheelRadius,.108f,Coral,8);
                rim.Bar(q*up*WheelRadius,q*up*WheelRadius+back*(CabinDepth-.88f),.092f,Gold,8);
            }
        }
        rim.Orb(zero,new Vector3(1.54f,1.54f,.46f),Coral,24);
        rim.Orb(back*.425f,new Vector3(1.34f,1.34f,.21f),Cream,20);
        rim.Star(back*.647f,1.24f,Gold,Quaternion.Euler(0,180,0));
        var wheel=rim.Finish("Spokes",tower,hub+back*.62f);
        for(int i=0;i<cars.Length;i++)
        {
            int paint=colors[i%colors.Length];
            var car=new Shapes();
            var rear=forward*.88f;
            car.Bar(rear,rear+up*2.48f,.067f,Cream,8);
            car.Orb(rear+up*AxleHeight,one*.155f,Gold,10);
            car.Disc(zero,.994f,.354f,paint,.133f,20);
            car.Disc(up*.194f,1,.084f,Gold,.033f,20);
            car.Disc(up*2.48f,1,.106f,Gold,.044f,20);
            car.Orb(up*2.535f,new Vector3(.984f,.35f,.984f),paint,14);
            for(int k=-1;k<=1;k+=2)
            {
                car.Bar(right*k*.88f,right*k*.88f+up*2.48f,.054f,Cream,8);
                car.Bar(right*k*.88f+up*.68f,back*.8f+up*.68f,.055f,paint,8);
            }
            car.Star(back*.831f+up*.68f,.234f,Gold,Quaternion.Euler(0,180,0));
            cars[i]=car.Finish("Cabin",wheel);
        }
        return wheel;
    }

    /// <summary>按累计时间计算风车旋转、木马起伏和摩天轮座舱位置。</summary>
    /// <param name="dt">本次推进的秒数，传 0 时只刷新当前姿态。</param>
    public void Tick(float dt)
    {
        clock+=dt;
        for(int i=0;i<blades.Length;i++)
            blades[i].localRotation=Quaternion.Euler(0,0,clock*(30+i*6)+i*32);
        carousel.localRotation=Quaternion.Euler(0,clock*SpinSpeed,0);
        for(int i=0;i<horses.Length;i++)
            horses[i].localPosition=Island.Polar(i*60,Track)+up*(1.432f+.259f*Mathf.Sin(clock*2.4f+i*Mathf.PI));
        rotor.localRotation=Quaternion.Euler(0,0,clock*13);
        var upright=Quaternion.Inverse(rotor.localRotation);
        for(int i=0;i<cars.Length;i++)
        {
            // 座舱悬挂点随轮盘公转，座舱自身乘以轮盘旋转的逆变换，使地板保持水平。
            cars[i].localRotation=upright;
            cars[i].localPosition=Quaternion.Euler(0,0,i*36)*down*WheelRadius+back*CabinDepth-upright*up*AxleHeight;
        }
    }

    /// <summary>按玩家位置更新可乘坐提示。</summary>
    /// <param name="player">玩家的世界坐标。</param>
    /// <param name="available">其他交互是否允许显示登乘提示。</param>
    public void CheckEntry(Vector3 player,bool available)
    {
        Prompt=RideKind.None;
        if(!available || Riding!=RideKind.None || player.y>1.15f) return;
        if((player-Roundabout).sqrMagnitude<5.32f*5.32f) Prompt=RideKind.Carousel;
        else if((player-WheelEntry).sqrMagnitude<3.24f*3.24f) Prompt=RideKind.Wheel;
    }

    /// <summary>按当前提示登乘。木马选距离玩家最近的座位，摩天轮选高度最低的座舱。</summary>
    /// <param name="from">登乘前玩家的世界坐标。</param>
    public void Board(Vector3 from)
    {
        if(Prompt==RideKind.None) return;
        Riding=Prompt;
        Prompt=RideKind.None;
        float best=float.PositiveInfinity;
        foreach(var t in Riding==RideKind.Carousel?horses:cars)
        {
            float cost=Riding==RideKind.Carousel?(t.position-from).sqrMagnitude:t.position.y;
            if(cost>=best) continue;
            best=cost;
            seat=t;
        }
    }

    /// <summary>清除乘坐状态并返回相应的落脚点。</summary>
    /// <returns>略高于出口地面的世界坐标，供角色控制器重新落地。</returns>
    public Vector3 Exit()
    {
        var landing=Riding==RideKind.Wheel?WheelEntry:Roundabout+back*4.65f;
        Reset();
        return landing+up*.25f;
    }

    /// <summary>解除座位绑定并清除提示，玩家位置由调用方处理。</summary>
    public void Reset(){ Riding=Prompt=RideKind.None; seat=null; }
}
