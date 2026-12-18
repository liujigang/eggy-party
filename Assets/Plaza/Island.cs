using UnityEngine;
using static UnityEngine.Vector3;

/// <summary>生成岛屿地形、步道和游乐机关，向玩家控制器提供碰撞位置、滑梯曲线与星星坐标。</summary>
public sealed class Island
{
    const int Cream=0xfff9e7, Gold=0xffc036, Coral=0xff5667, Aqua=0x19c7cf, Blue=0x2983eb, Violet=0x855ce8;
    readonly int[] palette = {Coral,Gold,Aqua,Blue,Violet,0xff91ba};
    readonly Transform root;
    readonly Shapes s = new Shapes();
    /// <summary>弹跳垫中心。外观绘制和玩家落点判定共用这组位置。</summary>
    public readonly Vector3[] pads = { new Vector3(-4,0,-6),new Vector3(10,0,-2),new Vector3(-4,0,8) };
    /// <summary>Radius 是可行走圆盘半径，Promenade 是环形步道中心线半径。</summary>
    public const float Radius=35.85f, Promenade=24.5f;
    /// <summary>以岛心为原点计算水平圆周上的位置。</summary>
    /// <param name="degrees">绕 Y 轴的角度，0 度指向正 Z 轴。</param>
    /// <param name="r">到岛心的水平距离。</param>
    /// <returns>位于 XZ 平面上的位置。</returns>
    public static Vector3 Polar(float degrees,float r)=>Quaternion.Euler(0,degrees,0)*forward*r;
    /// <summary>星星的悬浮基准位置。前八颗在中心游乐区，后八颗沿环形步道分布。</summary>
    public readonly Vector3[] stars = {
        new Vector3(-.04f,1.6f,-6.8f),new Vector3(-4,5,-6),new Vector3(10,5,-2),
        new Vector3(-4,5,8),new Vector3(6,1.6f,7),new Vector3(-9,6,8),
        new Vector3(-9,1,-7),new Vector3(0,1,15),
        Polar(22.5f,Promenade)+up,Polar(67.5f,Promenade)+up,
        Polar(112.5f,Promenade)+up,Polar(157.5f,Promenade)+up,
        Polar(202.5f,Promenade)+up,Polar(247.5f,Promenade)+up,
        Polar(292.5f,Promenade)+up,Polar(337.5f,Promenade)+up
    };
    /// <summary>可旋转平台的显示节点与足球节点。</summary>
    public Transform spinner, ball;
    /// <summary>控制足球运动的刚体，供踢球和掉落重置使用。</summary>
    public Rigidbody football;
    /// <summary>依次为平台高度、滑梯沿 Z 轴的水平长度和起点 Z 坐标。</summary>
    public const float Top=5, SlideLength=11, SlideStart=5;
    /// <summary>计算滑梯表面高度。网格和玩家轨迹共用这条两端平缓的曲线。</summary>
    /// <param name="t">从入口 0 到出口 1 的滑行进度。</param>
    /// <returns>对应位置的表面高度。</returns>
    public static float SlideHeight(float t) => Top*(1-t)*(1-t)*(1+2*t);

    /// <summary>创建第 8 层的地形节点，使其能参与跟随镜头避障和阴影投射检测。</summary>
    Transform Solid(string name,Vector3 center)
    {
        var t=Shapes.Pivot(name,root,center);
        t.gameObject.layer=8;
        return t;
    }

    /// <summary>将长方体加入静态显示网格，同时创建尺寸和旋转相同的独立碰撞体。</summary>
    void Block(Vector3 p,Vector3 size,int color,Quaternion q=default)
    {
        if(q==default) q=Quaternion.identity;
        s.Box(p,size,color,q);
        var t=Solid("Block",p);
        t.rotation=q;
        t.gameObject.AddComponent<BoxCollider>().size=size;
    }

    /// <summary>生成岛屿主体和外围景物。移动端按方位拆分外围网格，桌面端合入同一个静态网格。</summary>
    public Island(Transform parent)
    {
        root=parent;
        RenderSettings.skybox=new Material(Resources.Load<Shader>("CloudSky"));
        Ground();
        Playground();
        Lookout();
        Gate();
        // 将外圈分成 12 个扇区，每区三组树木，隔区放置亭子。移动端可单独剔除视野外的扇区。
        var sectors=new Shapes[12];
        for(int i=0;i<sectors.Length;i++) sectors[i]=Application.isMobilePlatform ? new Shapes() : s;
        Boardwalk(sectors);
        Landscape(sectors);
        if(Application.isMobilePlatform)
            foreach(var sector in sectors) sector.Finish("Outer scenery",root);
        s.Finish("Cloud Pier",root);
    }

    /// <summary>生成岛体、可行走的圆形地面与步道。</summary>
    void Ground()
    {
        s.Disc(down*.57f,Radius+.15f,1.1f,0x6be4af,.3f,112);
        s.Disc(down*1.28f,Radius-.05f,.65f,Cream,.22f,112);
        s.Disc(down*2.1f,Radius-.85f,1.4f,0x48b2ef,.52f,112);
        s.Orb(down*3.28f,new Vector3(Radius-2,3,Radius-2),0x3986d9,48);
        // 碰撞只需覆盖可行走的顶面。用中心和 96 个边缘点组成三角扇，省去装饰层的物理计算。
        var ground=Solid("Island",zero).gameObject.AddComponent<MeshCollider>();
        var mesh=new Mesh();
        Vector3[] v=new Vector3[97]; int[] tri=new int[288];
        for(int i=0;i<96;i++)
        {
            v[i+1]=Quaternion.Euler(0,i*3.75f,0)*forward*Radius;
            tri[i*3]=0; tri[i*3+1]=i+1; tri[i*3+2]=(i+1)%96+1;
        }
        mesh.vertices=v; mesh.triangles=tri; ground.sharedMesh=mesh;
        s.Disc(down*.064f,Promenade+2.2f,.1f,Cream,.01f,144);
        s.Disc(down*.057f,Promenade+1.92f,.09f,0xffca75,.01f,144);
        s.Disc(down*.052f,Promenade-1.92f,.084f,Cream,.01f,144);
        s.Disc(down*.049f,Promenade-2.2f,.082f,0x77dfad,.01f,144);
        s.Disc(down*.034f,18,.06f,0xfde5ad,.01f,112);
        s.Disc(down*.028f,16,.052f,0x8ae8be,.01f,112);
        for(int i=0;i<6;i++)
        {
            var q=Quaternion.Euler(0,i*60,0);
            s.Box(q*forward*14.4f + down*(.0155f-i*.0004f),new Vector3(3.8f,.035f,16.8f),0xffe5ad,q);
            for(int j=0;j<8;j++)
                s.Box(q*new Vector3(0,.005f,7.8f+j*1.9f),new Vector3(3.6f,.01f,1.8f),0xffedc3,q);
        }
        s.Disc(down*.015f,7.15f,.06f,Cream,.01f,96);
        s.Disc(zero,6.85f,.044f,0x36c6e3,.01f,96);
        s.Disc(up*.01f,6.12f,.04f,Cream,.01f,96);
        s.Disc(up*.02f,5.87f,.035f,0xffd473,.01f,96);
        s.Star(up*.043f,4.55f,Cream,Quaternion.Euler(-90,0,0),.001f);
        for(int i=0;i<40;i++)
        {
            var q=Quaternion.Euler(0,i*9,0);
            s.Box(q*forward*6.48f+up*.03f,new Vector3(.35f,.012f,.16f),Cream,q);
        }
    }

    /// <summary>生成弹跳垫、转盘和足球，分别由玩家逻辑、平台位移和刚体模拟驱动。</summary>
    void Playground()
    {
        foreach(Vector3 p in pads)
        {
            s.Disc(p+up*.1f,1.55f,.28f,0xe14a66);
            s.Disc(p+up*.23f,1.52f,.19f,Gold);
            s.Disc(p+up*.32f,1.28f,.07f,Coral);
            for(int i=0;i<12;i++)
            {
                var q=Quaternion.Euler(0,i*30,0);
                s.Box(p+q*forward*1.4f+up*.326f,new Vector3(.18f,.02f,.16f),Cream,q);
            }
            for(int j=0;j<2;j++)
            for(int k=-1;k<=1;k+=2)
                s.Box(p+new Vector3(k*.32f,.36f,j*.55f-.25f),new Vector3(.86f,.02f,.21f),Cream,Quaternion.Euler(0,k*32,0));
        }
        var deck=new Shapes();
        deck.Disc(zero,3.3f,.46f,Violet,.12f,64);
        deck.Disc(up*.22f,3.17f,.09f,0xc6a3ff,.04f,64);
        deck.Disc(up*.27f,1,.04f,Gold);
        deck.Star(up*.3f,.87f,Cream,Quaternion.Euler(-90,0,0),.01f);
        for(int i=0;i<8;i++)
        {
            var q=Quaternion.Euler(0,45*i,0);
            deck.Box(q*new Vector3(0,.27f,2),new Vector3(.42f,.02f,1.8f),Cream,q);
            deck.Orb(q*forward*3.26f,one*.14f,Gold,10);
        }
        // 显示网格随转盘旋转。碰撞体留在固定节点，角色随平台运动的位移由 Plaza.Move 计算。
        spinner=deck.Finish("Carousel",root,new Vector3(6,.23f,7),readable:true);
        var coll=Solid("Turntable",spinner.position).gameObject.AddComponent<MeshCollider>();
        coll.sharedMesh=spinner.GetComponent<MeshFilter>().sharedMesh;
        coll.convex=false;
        var b=new Shapes();
        b.Orb(zero,one*1.08f,0xfffdf3,40);
        for(int j=0;j<2;j++)
        for(int i=0;i<6;i++)
        {
            var q=Quaternion.Euler(0,i*72+j*36,0)*Quaternion.Euler((j*2-1)*(i==5?90:26.565f),0,0);
            b.Disc(q*forward*1.038f,.405f,.09f,0x303874,.017f,5,q*Quaternion.Euler(90,0,0));
        }
        ball=b.Finish("Football",root,new Vector3(2.2f,1.15f,-4));
        var sphere=ball.gameObject.AddComponent<SphereCollider>();
        sphere.radius=1.08f;
        sphere.material=new PhysicMaterial{bounciness=.55f,bounceCombine=PhysicMaterialCombine.Maximum};
        football=ball.gameObject.AddComponent<Rigidbody>();
        football.interpolation=RigidbodyInterpolation.Interpolate;
        football.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        football.drag=.3f; football.angularDrag=.46f;
    }

    /// <summary>创建通往高台的台阶、滑梯入口和沿曲线排列的滑道护栏。</summary>
    void Lookout()
    {
        // 台阶通往高台，附近的弹跳垫提供另一条登顶路线。
        for(int i=0;i<8;i++)
        {
            float h=(i+1)*.625f;
            Vector3 p=new Vector3(-14,h/2, -3.4f+i*1.65f);
            Block(p,new Vector3(3.6f,h,1.66f),i%2==0 ? 0x329fec : 0x42cbdd);
            s.Box(p+up*(h/2-.08f),new Vector3(3.63f,.16f,1.68f),Cream);
        }
        Block(new Vector3(-9.65f,2.5f,8),new Vector3(5.3f,5,6),0x6386ec);
        s.Box(new Vector3(-9.65f,4.78f,8),new Vector3(5.5f,.44f,6.12f),Gold);
        for(int i=0;i<3;i++)
            s.Disc(new Vector3(-6.96f,3.4f,6.2f+i*1.85f),.53f,.14f,Cream,.05f,24,Quaternion.Euler(0,0,-90));
        s.Bar(new Vector3(-11.6f,5,10),new Vector3(-11.6f,9,10),.08f,Cream);
        s.Box(new Vector3(-10.4f,8.2f,10),new Vector3(2.4f,1.38f,.12f),Coral);
        s.Star(new Vector3(-10.4f,8.2f,9.92f),.58f,Gold,Quaternion.Euler(0,180,0));
        // 将滑道分为 24 段，相邻碰撞块略微重叠，避免段与段之间出现缝隙。
        for(int i=0;i<24;i++)
        {
            Vector3 Point(float t)=>new Vector3(-9,SlideHeight(t),SlideStart-t*SlideLength);
            var a=Point(i/24f); var b=Point((i+1)/24f);
            var q=Quaternion.LookRotation(a-b);
            Block((a+b)*.5f-q*up*.1f,new Vector3(3,.2f,(b-a).magnitude+.02f),i%2==0?0xff9384:0xff8676,q);
            foreach(float x in new[]{-1.5f,1.5f})
            {
                var offset=new Vector3(x,.13f,0);
                s.Bar(a+offset,b+offset,.18f,Gold);
                s.Orb(a+offset,one*.18f,Gold,10);
            }
        }
    }

    /// <summary>在出生点前方的路线尽头搭建彩色拱门，框出中心游乐区末端的星星。</summary>
    void Gate()
    {
        int[] stripes={Coral,Gold,0x57dbab,Blue};
        for(int k=0;k<4;k++)
        {
            float r=3.7f-k*.44f;
            for(int i=0;i<24;i++)
            {
                Vector3 At(int j)
                {
                    float a=j*Mathf.PI/24;
                    return new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r+1.34f,16);
                }
                s.Bar(At(i),At(i+1),.246f,stripes[k]);
                s.Orb(At(i),one*.247f,stripes[k],10);
            }
            foreach(int sign in new[]{-1,1})
                s.Bar(new Vector3(sign*r,0,16),new Vector3(sign*r,1.34f,16),.245f,stripes[k]);
        }
        foreach(int sign in new[]{-1,1})
        {
            var basePos=new Vector3(sign*3,.47f,16);
            s.Orb(basePos,new Vector3(1.7f,.6f,1),Cream);
            s.Orb(basePos+up*.47f,one*.93f,Cream);
            s.Orb(basePos+right*.96f,one*.65f,Cream);
            s.Orb(basePos-right*.96f,one*.65f,Cream);
        }
        var sun=new Vector3(0,4.5f,15.55f);
        s.Disc(sun,1,.33f,0xf58137,.14f,40,Quaternion.Euler(90,0,0));
        s.Star(sun+back*.18f,1.23f,Gold,Quaternion.Euler(0,180,0));
    }

    /// <summary>绘制环形步道标线和六座亭子，给中心道路与外圈设施之间留出连续跑道。</summary>
    void Boardwalk(Shapes[] sectors)
    {
        for(int i=0;i<96;i++)
        {
            var q=Quaternion.Euler(0,i*3.75f,0);
            s.Box(q*forward*Promenade,new Vector3(.79f,.012f,.125f),Cream,q);
        }
        for(int i=0;i<6;i++)
        {
            var outer=sectors[i*2];
            var q=Quaternion.Euler(0,i*60,0);
            var p=q*forward*29;
            var paint=palette[i];
            outer.Disc(p,2.55f,.025f,paint,.01f,32);
            outer.Disc(p+up*.016f,2.35f,.024f,Cream,.01f,32);
            for(int k=-1;k<=1;k+=2)
            {
                var post=p+q*right*(k*1.83f);
                outer.Bar(post,post+up*3.1f,.10f,paint);
                outer.Disc(post+up*.18f,.26f,.36f,Gold,.06f,12);
            }
            for(int j=-3;j<=3;j++)
            {
                int stripe=j%2==0?Cream:paint;
                var strip=p+q*right*(j*.69f)+up*3.15f;
                outer.Box(strip,new Vector3(.69f,.2f,3.3f),stripe,q);
                for(int k=-1;k<=1;k+=2)
                    outer.Orb(strip+q*forward*(1.6f*k),new Vector3(.35f,.34f,.23f),stripe,10,q);
            }
            outer.Orb(p+up*3.27f,new Vector3(2.32f,.82f,1.55f),paint,16,q);
            outer.Star(p+up*4.12f-q*forward*.55f,.64f,Gold,q*Quaternion.Euler(0,180,0));
            outer.Box(p+q*forward+up*.32f,new Vector3(2.5f,.6f,.65f),paint,q);
            outer.Box(p+q*forward+up*.64f,new Vector3(2.6f,.1f,.72f),Gold,q);
        }
    }

    /// <summary>按固定随机种子布置植被和旗帜，使每次启动的景物布局一致。</summary>
    void Landscape(Shapes[] sectors)
    {
        var rng=new System.Random(72);
        float Next()=> (float)rng.NextDouble();
        for(int i=0;i<36;i++)
        {
            var q=Quaternion.Euler(0,10*i,0);
            var p=q*forward*(Radius-3.4f+Next()*1.6f);
            if(i%3!=0)
            {
                // 将花草限制在道路之间，避开滑梯和转盘。
                var patch=q*forward*(9.3f+Next()*5);
                if(Mathf.Abs(patch.x+9)>2 && (patch-spinner.position).sqrMagnitude>14)
                {
                    for(int k=0;k<4;k++)
                    {
                        Vector3 bud=patch+q*new Vector3(Next()*1.84f,0,Next()*1.8f);
                        s.Orb(bud,new Vector3(.20f,.085f,.32f),0x44c891,8,q);
                        s.Orb(bud+up*.13f,one*.13f,k%2==0?Cream:Gold,8);
                    }
                }
            }
            var outer=sectors[(i+1)%36/3];
            if(i%3!=0)
            {
                float h=1.7f+Next()*2;
                outer.Bar(p,p+up*h,.23f,0xd28859);
                outer.Orb(p+up*h,new Vector3(1.36f,1.85f,1.36f),i%4==0?0xff9abd:i%2==0?0x28c595:0x91dc54,16);
                outer.Orb(p+up*(h-.2f)+q*right*.9f,one*.92f,i%2==0?0x56de87:0xaff36d,12);
            }
            outer.Orb(p, new Vector3(1.7f,.65f,1.6f),0x40c681,12);
            for(int k=0;k<4;k++)
                outer.Orb(p+q*new Vector3(Next()*2-1,.39f,-1.15f),one*.19f,k%2==0?Cream:Gold,10);
            var cloud=q*forward*(49+Next()*25)+up*(Next()*12-8);
            for(int k=-2;k<=2;k++)
                outer.Orb(cloud+q*right*k*2.4f,new Vector3(3.6f,1.2f+Next()*2,3),0xf9fbff,12);
            var peak=q*forward*(55+Next()*15);
            outer.Orb(peak+down*13,new Vector3(8,14+Next()*11,8),i%2==0?0x7fc7fa:0x86e9d4,16);
            if(i%5!=1) continue;
            var basket=q*forward*41+up*(4.8f+Next()*3.5f);
            outer.Box(basket,new Vector3(1.4f,1,1.4f),0xec9851,q);
            for(int k=0;k<8;k++)
            {
                var dir=Quaternion.Euler(0,k*45,0)*forward;
                outer.Bar(basket+dir*.69f,basket+dir*1.65f+up*3,.048f,Cream,8);
                outer.Orb(basket+dir*1.66f+up*4.3f,new Vector3(1.39f,3.36f,1.39f),k%2==0?Cream:palette[(i/5+1)%6],16);
            }
        }
        for(int i=0;i<6;i++)
        {
            var q=Quaternion.Euler(0,i*60,0);
            // 东侧两排旗子向外移，给摩天轮座舱和木马跟随镜头留出空间。
            float depth=i==1 || i==2 ? 22.1f : 16.8f;
            Vector3 Post(float x,float y)=>q*new Vector3(x,y,depth);
            foreach(int x in new[]{-5,5})
            {
                s.Bar(Post(x,0),Post(x,5.4f),.11f,Cream);
                s.Orb(Post(x,5.4f),one*.3f,Gold,12);
            }
            for(int j=0;j<12;j++)
            {
                float x=-5+j*10/12f;
                Vector3 Rope(float dx)=>Post(dx,4.35f+dx*dx*.036f);
                s.Bar(Rope(x),Rope(x+.84f),.034f,Cream,8);
                s.Box(Rope(x+.42f)-up*.35f,new Vector3(.54f,.54f,.05f),palette[j%6],q*Quaternion.Euler(0,0,45));
            }
        }
    }
}
