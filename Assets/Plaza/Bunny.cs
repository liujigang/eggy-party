using UnityEngine;
using static UnityEngine.Vector3;

/// <summary>控制兔子的外观和局部动画。翻滚和压缩只作用于子节点，角色的碰撞胶囊始终直立。</summary>
public sealed class Bunny
{
    const int White=0xfff8ea, Rose=0xff8297, Ink=0x282348, Red=0xf64057, Yellow=0xffbd2f;
    Transform body;
    readonly Transform player;
    readonly Transform[] ears=new Transform[2], feet=new Transform[2], hands=new Transform[2];
    float stride;

    /// <summary>在玩家根节点下创建默认配色的兔子。</summary>
    public Bunny(Transform player)
    {
        this.player=player;
        Recolor(White,0x23bdc6);
    }

    /// <summary>按新的毛色和装饰色重建模型，保留玩家位置及控制器。</summary>
    /// <param name="coat">以 0xRRGGBB 表示的毛色。</param>
    /// <param name="accent">以 0xRRGGBB 表示的装饰色。</param>
    public void Recolor(int coat,int accent)
    {
        if(body)
        {
            // 这些网格由当前角色独立生成。换色时一并销毁，避免多次换装后仍占用内存。
            foreach(var filter in body.GetComponentsInChildren<MeshFilter>())
                Object.Destroy(filter.sharedMesh);
            Object.Destroy(body.gameObject);
        }
        var model=new Shapes();
        model.Orb(up*.12f,new Vector3(.63f,.58f,.57f),coat,32);
        model.Orb(down*.37f,new Vector3(.43f,.36f,.38f),accent,24);
        model.Orb(down*.24f,new Vector3(.55f,.15f,.54f),Red,24);
        model.Orb(new Vector3(0,-.58f,-.38f),one*.148f,coat);
        model.Orb(new Vector3(0,-.25f,-.54f),one*.115f,0xff6670);
        model.Orb(new Vector3(0,.027f,.57f),new Vector3(.05f,.034f,.024f),Ink);
        for(int i=0;i<2;i++)
        {
            float x=i*2-1;
            model.Orb(new Vector3(.225f*x,.13f,.538f),new Vector3(.057f,.098f,.039f),Ink);
            model.Orb(new Vector3(.235f*x,.17f,.57f),one*.019f,White,12);
            model.Orb(new Vector3(.36f*x,.02f,.459f),new Vector3(.093f,.047f,.034f),Rose,16,Quaternion.Euler(0,35*x,0));
            model.Orb(new Vector3(.102f*x,-.33f,-.56f),new Vector3(.09f,.18f,.05f),Red,16,Quaternion.Euler(0,0,35*x));
        }
        model.Star(new Vector3(-.417f,.38f,-.385f),.143f,Yellow,Quaternion.Euler(0,225,0));
        body=model.Finish("Pip",player,up*.83f);
        for(int i=0;i<2;i++)
        {
            float x=i*2-1;
            var ear=new Shapes();
            ear.Orb(up*.19f,new Vector3(.143f,.364f,.14f),coat,20);
            ear.Orb(new Vector3(0,.23f,.091f),new Vector3(.086f,.23f,.065f),Rose,16);
            ears[i]=ear.Finish("Ear",body,new Vector3(.24f*x,.566f,0));
            var foot=new Shapes();
            foot.Orb(zero,new Vector3(.166f,.131f,.219f),Yellow);
            feet[i]=foot.Finish("Shoe",body);
            var hand=new Shapes();
            hand.Orb(down*.07f,new Vector3(.128f,.181f,.126f),coat);
            hands[i]=hand.Finish("Paw",body,new Vector3(.447f*x,-.335f,0));
        }
    }

    /// <summary>根据移动状态更新身体起伏、翻滚、耳朵和四肢的姿态。</summary>
    /// <param name="run">归一化跑动强度，范围为 0 到 1。</param>
    /// <param name="roll">翻滚进度，0 到 1 对应绕横轴转一周。</param>
    /// <param name="airborne">是否处于腾空状态。</param>
    /// <param name="squash">竖向压缩量，同时控制横向膨胀。</param>
    /// <param name="mounted">是否采用骑木马的手脚姿态。</param>
    public void Animate(float run,float roll,bool airborne,float squash,bool mounted=false)
    {
        stride+=Time.deltaTime*(6+run*9);
        float step=Mathf.Sin(stride)*run;
        float bob=Mathf.Abs(step)*.089f+.016f*Mathf.Sin(Time.time*3);
        body.localPosition=up*(.83f+bob-squash*.42f);
        body.localScale=new Vector3(1+squash*.5f,1-squash,1+squash*.5f);
        body.localRotation=Quaternion.Euler(roll*360+run*8,0,step*4);
        for(int i=0;i<2;i++)
        {
            float x=i*2-1;
            feet[i].localPosition=mounted?new Vector3(x*.435f,-.767f,.094f):new Vector3(x*.196f,-.694f+Mathf.Max(0,x*step)*.134f,.043f+step*x*.214f);
            hands[i].localRotation=mounted?Quaternion.Euler(-61,0,x*8):Quaternion.Euler(step*x*54,0,x*(airborne?92:24));
            ears[i].localRotation=Quaternion.Euler(-run*29-10-6*Mathf.Cos(stride),0,-x*(12+Mathf.Sin(stride)*4));
        }
    }
}
