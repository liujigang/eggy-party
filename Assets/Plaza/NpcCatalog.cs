using UnityEngine;
using static NpcId;
using static NpcPose;

/// <summary>集中定义岛上角色的外观、站位、行为和双语台词。编号顺序与配置数组保持一致。</summary>
public static class NpcCatalog
{
    const int Cream=0xfff8ea,Gold=0xffbd2f,Pink=0xff91ba,Red=0xf64057,Blue=0x2983eb,
              Ink=0x282348,Aqua=0x19c7cf,Violet=0x855ce8,Leaf=0x56de87;

    /// <summary>将一行配置展开为角色定义。中英文对白都按竖线分成四句，前三句是正常对话，末句是重复交谈的回复。</summary>
    static NpcDef Make(NpcId id,string name,string en,NpcAct act,NpcPose pose,
        float x,float z,float yaw,int body,int accent,int shoe,string zhLines,string enLines)
    {
        var zh=zhLines.Split('|');
        var english=enLines.Split('|');
        NpcLine Line(int i)=>new NpcLine(zh[i],english[i]);
        return new NpcDef{
            id=id,nameZh=name,nameEn=en,act=act,pose=pose,
            // 分组依赖枚举顺序，调整 NpcId 排列时需同步检查这两处分界。
            kind=id<=Yolk?NpcKind.Resident:id<=Scribe?NpcKind.Seasonal:NpcKind.Collab,
            anchor=new Vector3(x,id==Reception?5.04f:.04f,z),yaw=yaw,
            body=body,accent=accent,shoe=shoe,voicePitch=.87f+((int)id*7%11)*.035f,
            lines=new[]{Line(0),Line(1),Line(2)},repeat=new[]{Line(3)}
        };
    }

    /// <summary>按 NpcId 下标排列的角色表。增删角色时同步更新枚举，新增中文台词还需检查字体字形。</summary>
    public static readonly NpcDef[] All={
        Make(Doctor,"薄荷医生","Mint",NpcAct.Recolor,Stand,-11.6f,.4f,145,Cream,Aqua,Pink,
            "坐好，别动耳朵。|薄荷、桃子、奶油，今天轮到哪种颜色？|好啦，照照镜子吧！|颜料还没干，再等一会儿。",
            "Hold those ears still.|Mint, peach or cream today?|All done! Take a look.|Let the paint dry first."),
        Make(Trend,"闪拍","Tempo",NpcAct.Emote,Dance,2.4f,10.6f,200,Violet,Gold,Aqua,
            "一起来跳舞！|左一步，右一步，转个圈。|接下来八秒，试试跑得多快！|先让我歇一拍。",
            "Dance with me!|Left, right, spin!|Run faster for eight seconds!|Give me a beat."),
        Make(Grind,"小搬运工","Pip Box",NpcAct.Roam,Work,8.6f,-7.2f,220,Cream,Blue,Gold,
            "小心这箱云砖。|我正给外环的小亭子送货。|分你一点力气，跳得更高！|还有一箱就送完了。",
            "Cloud bricks coming through!|A delivery for the promenade.|Have a little extra jump power!|One more box to go."),
        Make(Imp,"夜曲","DJ Plum",NpcAct.Music,Music,3.4f,2.2f,210,0x57368f,Red,Pink,
            "听见云朵的低音了吗？|给身边的朋友一个信号。|八秒舞会，开始！|唱片还在转呢。",
            "Hear the clouds rumbling?|Gather your friends.|Eight seconds of dancing!|The record is still spinning."),
        Make(Grandpa,"萝卜爷爷","Sprout",NpcAct.Emote,Work,-13,17,155,Cream,Leaf,Gold,
            "刚种下的萝卜，别踩啦。|浇三次水，再数到三。|看，连你也能跳得更高！|等它们再长高一点。",
            "Mind my baby carrots.|Three drops of water.|Now you can jump higher too!|Let them grow a bit."),
        Make(Yolk,"许愿星","Wisp",NpcAct.Boost,Stand,0,0,180,Gold,Cream,Red,
            "想许一个愿望吗？|十颗星可以换一次祝福。|接住这份十二秒的好运！|下个愿望还在路上。",
            "Make a wish?|Trade ten stars for a blessing.|Catch twelve seconds of luck!|Wait for the next wish."),
        Make(Rapper,"麦麦","Echo",NpcAct.Emote,Conduct,-3.6f,4.8f,160,Violet,Gold,Cream,
            "给我一段节拍。|彩虹门外绕一圈，满天星星落脚边。|接下来轮到你唱！|让我再押一个韵。",
            "Give me a beat.|Stars and stripes along the street!|Your turn to sing!|Thinking of another rhyme."),
        Make(Duelist,"风锋","Striker",NpcAct.Emote,Guard,-1.6f,-3.4f,160,Aqua,Cream,Blue,
            "看见大足球了吗？|站稳，我要传球了。|接球！再送你一段冲刺。|下一球交给你。",
            "See that ball?|Ready for a pass?|Catch! Enjoy the extra speed.|Your shot next."),
        Make(Lion,"金铃狮","Jingle",NpcAct.Emote,Dance,-24,-14,65,Red,Gold,Cream,
            "听，铃铛响了。|跟着我绕一圈吧！|最后一步要跳起来！|铃铛也要休息。",
            "Hear my bells?|Follow me in a circle.|Jump on the last beat!|The bells need a break."),
        Make(Princess,"桃花公主","Petal",NpcAct.Emote,Sit,24,14,240,Pink,Cream,Gold,
            "欢迎来到花亭。|跟我学个屈膝礼。|花瓣落下的时候记得许愿！|你学得真快。",
            "Welcome to my flower tent.|Try a little curtsy.|Wish upon a petal!|You learn quickly."),
        Make(Tycoon,"金豆掌柜","Copper",NpcAct.Emote,Sit,18,9,220,Gold,Ink,Red,
            "一枚，两枚，三枚……|你问我最宝贝什么？|当然是这座岛上的朋友。|哎呀，又要从头数了。",
            "One, two, three coins...|My greatest treasure?|Friends on this island!|Lost count again."),
        Make(Sheriff,"泡泡巡官","Bubbles",NpcAct.Emote,Guard,0,28,180,Blue,Gold,Ink,
            "外环巡逻结束。|你听过会唱歌的泡泡吗？|跟着泡泡往上跳！|一切平安。",
            "Patrol complete.|Ever heard bubbles sing?|Jump up with the bubbles!|All clear."),
        Make(Reception,"观星员","Nova",NpcAct.Warp,Conduct,-10.2f,9.4f,175,0x8fb6ff,Cream,Aqua,
            "这里是观星台。|从高处看，步道像个大星环。|送你一阵上升气流！|别忘了试试滑梯。",
            "Welcome to the lookout.|See the ring around the island?|Ride the rising breeze!|Try the slide too."),
        Make(Balloon,"气球邮差","Puff",NpcAct.Boost,Stand,2.7f,-9.6f,215,Cream,Red,Aqua,
            "有一只气球寄给你。|抓紧绳子，从弹跳垫起飞。|八秒内你会慢慢飘落。|下一袋气球还没到。",
            "A balloon just for you.|Try a spring pad.|Float down slowly for eight seconds!|The next bag is on its way."),
        Make(Scribe,"墨点","Inky",NpcAct.Emote,Sweep,-24,14,120,Ink,Cream,Gold,
            "毛笔蘸点星光。|写下平安，挂在耳朵上。|带着它去散步吧。|墨还没有干。",
            "Dip a brush in starlight.|A lucky sign above your ears.|Take it for a walk.|The ink is still wet."),
        Make(Dong,"卷角铃","Chime",NpcAct.Kick,Stand,10.6f,4,240,Cream,Pink,Gold,
            "叮咚！|朝我跑过来试试看。|我的卷角很有弹性！|叮咚。",
            "Ding!|Run straight at me.|My curls are springy!|Ding dong!"),
        Make(Berry,"草莓列车长","Berry",NpcAct.Roam,Sit,Island.Promenade,0,270,0xff6670,Leaf,Cream,
            "环岛列车要出发了。|沿着橙色步道跟着我。|靠近一点，送你十二秒加速！|列车正在休整。",
            "The island express is leaving.|Follow the orange ring.|Stay close for a speed boost!|Taking a station break.")
    };

    /// <summary>按编号读取角色配置。没有目标时返回 null。</summary>
    public static NpcDef Get(NpcId id)=>id==None?null:All[(int)id];

    /// <summary>检查角色索引、站位、最小间距和对白格式。</summary>
    /// <returns>所有角色均满足约束时返回 true，否则在第一处异常返回 false。</returns>
    public static bool Validate()
    {
        for(int i=0;i<All.Length;i++)
        {
            var d=All[i];
            if((int)d.id!=i || d.radius<=0 || d.anchor.magnitude>Island.Radius-2 ||
               d.anchor.y!=(d.id==Reception?5.04f:.04f) || string.IsNullOrEmpty(d.nameZh) ||
               d.lines.Length!=3 || d.repeat.Length!=1) return false;
            for(int j=0;j<i;j++)
                if((d.anchor-All[j].anchor).sqrMagnitude<3.2f*3.2f) return false;
            foreach(var lines in new[]{d.lines,d.repeat})
                foreach(var line in lines)
                    if(string.IsNullOrEmpty(line.zh)||string.IsNullOrEmpty(line.en)||line.en.Length>42) return false;
        }
        return true;
    }
}
