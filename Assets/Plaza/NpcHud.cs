using UnityEngine;

/// <summary>负责角色交互界面，包括对白、头顶提示、乘坐按钮和临时效果倒计时。</summary>
public sealed class NpcHud
{
    readonly Font font=Resources.Load<Font>("NpcFont");
    readonly Texture2D disc=PlazaInput.Image(p=>p.sqrMagnitude<.98f);
    readonly string[] seconds=new string[61];
    GUIStyle text;
    static readonly Color Ink=new Color(.12f,.16f,.34f),Mint=new Color(.03f,.67f,.71f);
    Vector2 button;
    Rect rideButton;
    bool active;
    int letters;
    string source,partialLine;

    /// <summary>缓存倒计时文字。中文字体缺失时，名称和台词统一回退到英文。</summary>
    public NpcHud()
    {
        if(!font) Debug.LogWarning("NPC font missing, fallback to en");
        for(int i=0;i<seconds.Length;i++) seconds[i]=i+"s";
    }

    /// <summary>按字体可用性读取当前句的中文或英文文本。</summary>
    string Body(NpcActor a)
    {
        var line=a.script[a.line];
        return font?line.zh:line.en;
    }
    /// <summary>为角色名选择与台词一致的显示语言。</summary>
    string Name(NpcActor a)=>font?a.def.nameZh:a.def.nameEn;
    /// <summary>按每秒 26 个字符判断当前句是否已全部显示。</summary>
    public bool Revealed(NpcActor a)=>a.elapsed*26>=Body(a).Length;

    /// <summary>判断触点是否落在最近一次重绘记录的有效按钮范围内。</summary>
    /// <param name="p">以屏幕左下角为原点、已除以界面缩放比例的坐标。</param>
    public bool Hit(Vector2 p)=>rideButton.Contains(p) || (active && (button-p).sqrMagnitude<=52*52);
    /// <summary>用白色纹理绘制指定颜色和圆角半径的面板。</summary>
    static void Panel(Rect r,Color c,float round)
        =>GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,round);

    /// <summary>复用文字样式，在指定逻辑区域内绘制标签。</summary>
    void Label(Rect rect,string value,int size,Color color,TextAnchor align=TextAnchor.MiddleCenter)
    {
        text.fontSize=size;
        text.alignment=align;
        text.normal.textColor=color;
        GUI.Label(rect,value,text);
    }

    /// <summary>重绘临时效果和当前交互界面，同时记录供输入系统命中检测的按钮位置。</summary>
    public void Paint(Camera cam,NpcActor speaker,NpcActor target,bool interactable,Plaza.Power power,Fairground fair)
    {
        if(Event.current.type!=EventType.Repaint) return;
        if(text==null)
        {
            text=new GUIStyle(GUI.skin.label);
            if(font) text.font=font;
        }
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        var safe=Screen.safeArea;
        float left=safe.xMin/scale,right=safe.xMax/scale;
        float top=(Screen.height-safe.yMax)/scale,bottom=(Screen.height-safe.yMin)/scale;
        // IMGUI 使用左上角原点。保存旧矩阵，确保这次缩放不会影响其他界面。
        var matrix=GUI.matrix;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        GUI.color=Color.white;
        active=false;
        rideButton=default;
        if(power.timer>0)
        {
            var timer=new Rect(left+42,top+111,151,45);
            Panel(timer,Ink,22);
            string kind=power.fall>0?(font?"缓降":"Float"):power.run>1?(font?"加速":"Run"):(font?"高跳":"Jump");
            Label(new Rect(timer.x,timer.y,88,45),kind,20,Color.white);
            Label(new Rect(timer.x+77,timer.y,66,45),seconds[Mathf.Clamp(Mathf.CeilToInt(power.timer),1,60)],20,Color.cyan);
        }
        if(speaker!=null)
        {
            var box=new Rect(left+42,bottom-173,right-left-84,137);
            Panel(box,new Color(1,1,1,.96f),30);
            Panel(new Rect(box.x+18,box.y+13,206,44),Mint,21);
            Label(new Rect(box.x+18,box.y+13,206,44),Name(speaker),23,Color.white);
            string sentence=Body(speaker);
            int count=Mathf.Min(sentence.Length,(int)(speaker.elapsed*26));
            // 仅在句子或已显示字数改变时截取文本，避免每次重绘都创建新字符串。
            if(sentence!=source || count!=letters)
            {
                letters=count;
                source=sentence;
                partialLine=source.Substring(0,letters);
            }
            Label(new Rect(box.x+30,box.y+59,box.width-240,65),partialLine,27,Ink,TextAnchor.MiddleLeft);
            Label(new Rect(box.xMax-195,box.y+61,164,57),font?"点击继续  >":"Next  >",22,Mint);
        }
        else if(fair.Riding!=RideKind.None || fair.Prompt!=RideKind.None)
        {
            bool aboard=fair.Riding!=RideKind.None;
            string action=aboard?(font?"下车":"Get off"):
                fair.Prompt==RideKind.Wheel?(font?"乘坐摩天轮":"Sky wheel"):(font?"乘坐旋转木马":"Carousel");
            var box=new Rect((left+right)*.5f-133,bottom-132,266,76);
            // 将绘制区域换回左下角原点，与 PlazaInput 传入的触点坐标保持一致。
            rideButton=new Rect(box.x,Screen.height/scale-box.yMax,box.width,box.height);
            Panel(new Rect(box.x,box.y+5,box.width,box.height),Ink,38);
            Panel(box,Color.white,38);
            Panel(new Rect(box.x+5,box.y+5,box.width-10,box.height-10),aboard?Ink:Mint,33);
            Label(box,Application.isMobilePlatform?action:"E   "+action,26,Color.white);
        }
        else if(target!=null)
        {
            // 先投影到归一化视口，再按屏幕尺寸定位。这样提示不会跟随离屏纹理分辨率变化。
            var p=cam.WorldToViewportPoint(target.head+Vector3.up*.55f);
            if(p.z>0)
            {
                float x=Mathf.Clamp(p.x*Screen.width/scale,left+232,right-230);
                float y=Mathf.Clamp((1-p.y)*Screen.height/scale,top+128,bottom-270);
                if(interactable)
                {
                    button=new Vector2(x,Screen.height/scale-y);
                    active=true;
                    Panel(new Rect(x-85,y-105,170,46),Ink,23);
                    Label(new Rect(x-85,y-105,170,46),Name(target),22,Color.white);
                    GUI.DrawTexture(new Rect(x-51,y-51,102,102),disc);
                    GUI.color=Mint;
                    GUI.DrawTexture(new Rect(x-45,y-45,90,90),disc);
                    GUI.color=Color.white;
                    Label(new Rect(x-46,y-46,92,92),Application.isMobilePlatform?(font?"对话":"Talk"):"E",25,Color.white);
                }
                else
                {
                    Panel(new Rect(x-52,y-58,104,40),Ink,19);
                    for(int i=-1;i<=1;i++) GUI.DrawTexture(new Rect(x-6+i*22,y-44,12,12),disc);
                }
            }
        }
        GUI.matrix=matrix;
    }
}
