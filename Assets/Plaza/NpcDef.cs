using UnityEngine;

/// <summary>角色在 NpcCatalog.All 中的索引。None 为无目标标记，不能直接用作数组下标。</summary>
public enum NpcId { None=-1,Doctor,Trend,Grind,Imp,Grandpa,Yolk,Rapper,Duelist,Lion,Princess,Tycoon,Sheriff,Reception,Balloon,Scribe,Dong,Berry }
/// <summary>角色分组，供按主题筛选可见角色使用。</summary>
public enum NpcKind { Resident,Seasonal,Collab }
/// <summary>完整对话后执行的互动类型，具体奖励由角色和场景共同决定。</summary>
public enum NpcAct { Lines,Emote,Recolor,Music,Boost,Warp,Roam,Kick }
/// <summary>角色模型的基础动作，可被行走、交谈和群舞覆盖。</summary>
public enum NpcPose { Stand,Dance,Work,Conduct,Sweep,Music,Guard,Sit }
/// <summary>单个角色的交互状态，依次表示待机、注意玩家、交谈、表演和冷却。</summary>
public enum NpcState { Idle,Notice,Talk,Act,Cool }

/// <summary>一句对白的中英文版本及用于立即显示整句的时间值。</summary>
public readonly struct NpcLine
{
    /// <summary>同一句对白的中文文本与英文备用文本。</summary>
    public readonly string zh,en;
    /// <summary>跳过逐字显示时写入的已播放时间，单位为秒。实际翻页仍由玩家确认。</summary>
    public readonly float hold;
    /// <summary>创建一对含义对应的中英文台词。</summary>
    public NpcLine(string zh,string en,float hold=2.2f)
    {
        this.zh=zh; this.en=en; this.hold=hold;
    }
}

/// <summary>角色的初始配置。位置变化、当前对白和冷却时间等运行状态由 NpcActor 管理。</summary>
public sealed class NpcDef
{
    /// <summary>用于查找角色的唯一编号。</summary>
    public NpcId id;
    /// <summary>界面使用的中文和英文名称。</summary>
    public string nameZh,nameEn;
    /// <summary>可见性筛选使用的角色分组。</summary>
    public NpcKind kind;
    /// <summary>对话结算时使用的行为。</summary>
    public NpcAct act;
    /// <summary>没有其他动作覆盖时的默认姿态。</summary>
    public NpcPose pose;
    /// <summary>角色的初始位置，也是巡游结束后的归位参考点。</summary>
    public Vector3 anchor;
    /// <summary>依次为初始朝向角度、交互半径、冷却秒数和语音音调倍率。</summary>
    public float yaw,radius=2.2f,cooldown=18,voicePitch;
    /// <summary>身体、装饰与鞋子的 RGB 配色。</summary>
    public int body,accent,shoe;
    /// <summary>完整对话与冷却期间使用的简短回复。</summary>
    public NpcLine[] lines,repeat;
}
