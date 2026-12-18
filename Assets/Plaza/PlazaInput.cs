using UnityEngine;
using static UnityEngine.Mathf;

/// <summary>将多点触摸、鼠标和键盘转换为统一的移动、视角和动作输入，同时绘制触控界面。</summary>
public sealed class PlazaInput
{
    // 非负值表示手指编号，-1 表示鼠标，-2 表示这个操作当前没有绑定输入。
    const int None=-2;
    int move= None, camera= None, jump= None, roll= None;
    Vector2 center, jumpCenter, rollCenter, resetCenter, mouse;
    /// <summary>axes 为长度不超过 1 的移动向量，look 为本帧累积的镜头旋转增量。</summary>
    public Vector2 axes, look;
    /// <summary>以 Down 结尾的值只表示本帧按下。uiLock 由对话状态控制，将新触摸解释为确认。</summary>
    public bool jumpDown, rollDown, resetDown, confirmDown, uiLock;
    readonly NpcDirector npcs;
    string scoreLabel;
    int lastScore=-1;
    float scale;
    Rect safe;
    readonly Texture2D disc, star, arrow, curl, home;
    GUIStyle label;

    /// <summary>按形状判定函数生成可着色的白色图标。</summary>
    /// <param name="inside">接收以中心为原点、坐标约在 -1 至 1 之间的采样点。返回 true 的像素不透明。</param>
    /// <returns>已上传到显存的 160×160 纹理。</returns>
    public static Texture2D Image(System.Func<Vector2,bool> inside)
    {
        var texture=new Texture2D(160,160,TextureFormat.RGBA32,true);
        Color32[] pixels=new Color32[160*160];
        for(int i=0;i<pixels.Length;i++)
        {
            var p=new Vector2(i%160-79.5f,i/160-79.5f)/80;
            pixels[i]=new Color32(255,255,255,inside(p)?(byte)255:(byte)0);
        }
        texture.SetPixels32(pixels);
        texture.Apply(true,true);
        return texture;
    }

    /// <summary>生成摇杆和操作按钮图标，复用角色交互系统提供的点击区域。</summary>
    public PlazaInput(NpcDirector npcs)
    {
        this.npcs=npcs;
        disc=Image(p=>p.sqrMagnitude<.98f);
        arrow=Image(p=>(Abs(p.x)<.146f && p.y>-.58f && p.y<.44f)
                    || (Abs(p.y+Abs(p.x)-.5f)<.2f && Abs(p.x)<.6f));
        curl=Image(p=>(Abs(p.magnitude-.44f)<.109f && (p.y<0 || p.x<0 || p.y>.34f))
            || (p.x>0 && p.x<.6f && p.y>.08f && p.y<p.x+.08f && p.y<.68f-p.x*.54f));
        home=Image(p=> (Abs(p.x)<.61f && Abs(p.y+Abs(p.x)-.54f)<.14f)
                 || (Abs(p.x)<.425f && p.y>-.49f && p.y<.12f && (Abs(p.x)>.13f || p.y>-.13f)));
        star=Image(p=>{
            float t=Repeat(Atan2(p.x,p.y)+PI/5,2*PI/5)-PI/5;
            return p.magnitude*(Cos(t)+1.92f*Sin(Abs(t)))<.96f;
        });
    }

    /// <summary>按触点编号分配和释放操作。一次按下确定用途，后续移动即使跨过屏幕中线也不改变用途。</summary>
    /// <param name="id">手指编号，鼠标传 -1。</param>
    /// <param name="p">换算到界面逻辑坐标的位置，原点在左下角。</param>
    /// <param name="delta">本帧在同一坐标系中的位移。</param>
    /// <param name="phase">按下、移动、静止、抬起或取消。</param>
    void Touch(int id, Vector2 p, Vector2 delta, TouchPhase phase)
    {
        if(phase==TouchPhase.Ended||phase==TouchPhase.Canceled)
        {
            if(id==move){move=None; axes=Vector2.zero;}
            if(id==camera) camera=None;
            if(id==jump) jump=None;
            if(id==roll) roll=None;
            return;
        }
        if(phase==TouchPhase.Began)
        {
            // 先判断对话和按钮。只有未被界面消费的触点才可能控制摇杆或镜头。
            if(uiLock){ confirmDown=true; return; }
            if((p-resetCenter).magnitude<48){resetDown=true;return;}
            if(npcs.Hit(p)){ confirmDown=true; return; }
            if(npcs.Riding){ if(camera==None) camera=id; return; }
            if((p-jumpCenter).magnitude<86){jump=id; jumpDown=true;return;}
            if((p-rollCenter).magnitude<68){roll=id; rollDown=true;return;}
            if(id!=-1 && p.x<safe.center.x && move==None)
            {
                move=id; center=p;
            }
            else if(camera==None) camera=id;
        }
        if(id==move) axes=Vector2.ClampMagnitude((p-center)/76,1);
        if(id==camera) look+=delta*.165f;
    }

    /// <summary>解除所有触点绑定并停止摇杆移动，供失焦、重生或切换交互状态时调用。</summary>
    public void Reset()
    {
        move=camera=jump=roll=None;
        axes=Vector2.zero;
    }

    /// <summary>每帧重算安全区和按钮位置，读取触摸与键鼠输入，刷新本帧的动作标记。</summary>
    public void Read()
    {
        // 以 1280×720 为布局基准。输入和绘制共用同一缩放比例，不受三维场景渲染分辨率影响。
        scale=Min(Screen.width/1280f,Screen.height/720f);
        safe=new Rect(Screen.safeArea.position/scale,Screen.safeArea.size/scale);
        jumpCenter=new Vector2(safe.xMax-126,safe.yMin+147);
        rollCenter=new Vector2(safe.xMax-296,safe.yMin+108);
        resetCenter=new Vector2(safe.xMax-68,safe.yMax-62);
        if(move==None) center=new Vector2(safe.xMin+170,safe.yMin+152);
        confirmDown=Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.F);
        jumpDown=Input.GetKeyDown(KeyCode.Space);
        rollDown=Input.GetKeyDown(KeyCode.LeftShift)||Input.GetKeyDown(KeyCode.R);
        resetDown=Input.GetKeyDown(KeyCode.Home)||Input.GetKeyDown(KeyCode.H);
        look=Vector2.zero;
        for(int i=0;i<Input.touchCount;i++)
        {
            var t=Input.GetTouch(i);
            Touch(t.fingerId,t.position/scale,t.deltaPosition/scale,t.phase);
        }
        if(!Application.isMobilePlatform)
        {
            var current=(Vector2)Input.mousePosition/scale;
            if(Input.GetMouseButton(0)||Input.GetMouseButtonUp(0))
                Touch(-1,current,Input.GetMouseButtonDown(0)?Vector2.zero:current-mouse,
                    Input.GetMouseButtonDown(0)?TouchPhase.Began:Input.GetMouseButtonUp(0)?TouchPhase.Ended:TouchPhase.Moved);
            mouse=current;
        }
        // 有手指控制摇杆时优先保留模拟量，避免键盘的零输入覆盖触摸。
        if(move==None)
        {
            int Key(KeyCode k)=>Input.GetKey(k)?1:0;
            axes=Vector2.ClampMagnitude(new Vector2(Key(KeyCode.D)-Key(KeyCode.A),Key(KeyCode.W)-Key(KeyCode.S)),1);
        }
    }

    /// <summary>在重绘事件中绘制摇杆、动作按钮和星星余额。</summary>
    /// <param name="score">玩家当前持有的星星数。</param>
    /// <param name="max">岛上星星总数。</param>
    public void Paint(int score,int max)
    {
        if(Event.current.type!=EventType.Repaint) return;
        Color navy=new Color(.09f,.19f,.41f,.56f), white=Color.white;
        void Draw(Texture tex,Vector2 p,float radius,Color c)
        {
            GUI.color=c;
            // 触摸坐标从左下角起算，IMGUI 从左上角起算，在绘制边界翻转纵轴。
            GUI.DrawTexture(new Rect((p.x-radius)*scale,Screen.height-(p.y+radius)*scale,2*radius*scale,2*radius*scale),tex);
        }
        void Button(Vector2 p,float radius,Texture icon,Color top,Color bottom,bool pressed)
        {
            if(pressed)radius*=.88f;
            Draw(disc,p+Vector2.down*5,radius+3,bottom);
            Draw(disc,p,radius+3,white);
            Draw(disc,p,radius-3,top);
            Draw(icon,p+Vector2.down*3,radius*.93f,bottom);
            Draw(icon,p,radius*.93f,white);
        }
        if(!npcs.Talking && !npcs.Riding)
        {
            Draw(disc,center,100,new Color(1,1,1,.68f));
            Draw(disc,center,95,new Color(.08f,.2f,.46f,.35f));
            Draw(disc,center+axes*65,41,white);
            Draw(disc,center+axes*65,31,new Color(.75f,.93f,1));
            Button(jumpCenter,76,arrow,new Color(1,.54f,.17f),new Color(.89f,.27f,.16f),jump!=None);
            Button(rollCenter,59,curl,new Color(.14f,.79f,.91f),new Color(.12f,.44f,.8f),roll!=None);
        }
        if(!npcs.Talking)
        {
            Button(resetCenter,34,home,new Color(.39f,.47f,.92f),new Color(.25f,.3f,.71f),false);
        }
        var a=new Vector2(safe.xMin+69,safe.yMax-62);
        var badge=score==max?new Color(.12f,.65f,.53f):navy;
        Draw(disc,a,29,badge);
        Draw(disc,a+Vector2.right*128,29,badge);
        GUI.color=badge;
        GUI.DrawTexture(new Rect(a.x*scale,Screen.height-(a.y+28.7f)*scale,128*scale,57.4f*scale),Texture2D.whiteTexture);
        Draw(star,a+Vector2.down*3,37,new Color(1,.5f,.06f));
        Draw(star,a,35,new Color(1,.88f,.19f));
        GUI.color=white;
        if(label==null) label=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,wordWrap=false};
        label.fontSize=RoundToInt(31*scale);
        label.normal.textColor=white;
        if(score!=lastScore){lastScore=score;scoreLabel=score+" / "+max;}
        GUI.Label(new Rect((a.x+25)*scale,Screen.height-(a.y+30)*scale,122*scale,60*scale),scoreLabel,label);
    }
}
