using System;

/// <summary>根据硬件设置初始画质和最高档位，再按实测帧率逐档调整。只保存决策状态，具体渲染由 MobileQuality 执行。</summary>
internal sealed class QualityGovernor
{
    /// <summary>当前画质档位，范围为 0 至 4。档位越高，目标帧率、分辨率或采样数越高。</summary>
    public int Level { get; private set; }
    /// <summary>这台设备允许尝试的最高档位。持续流畅也不会突破此上限。</summary>
    public int Ceiling { get; }
    /// <summary>场景纹理的短边上限，单位为像素。第 1、2 档均为 720，区别在目标帧率。</summary>
    public int ShortEdge => Level==0 ? 540 : Level<=2 ? 720 : Level==3 ? 900 : 1080;
    /// <summary>提交给 Unity 的目标帧率。第 0、1 档为 30，其余档位为 60。</summary>
    public int TargetFPS => Level<2 ? 30 : 60;
    /// <summary>场景纹理每像素请求的采样数。仅第 4 档请求 2× MSAA，1 表示不启用多重采样。</summary>
    public int Samples => Level==4 ? 2 : 1;

    // 以秒计。每个采样窗口约 2 秒，首次升档前至少要连续稳定 30 秒。
    const float Window=2, FirstProbe=30;
    float settle,elapsed,stable,probeDelay=FirstProbe;
    int frames,slowWindows;

    /// <summary>根据内存、逻辑处理器数和着色器能力分档。</summary>
    /// <param name="ramMB">设备系统内存总量，单位为 MB。</param>
    /// <param name="cores">系统报告的逻辑处理器数量。</param>
    /// <param name="shaderLevel">Unity 报告的着色器能力等级，例如 45 对应 4.5 级别。</param>
    public QualityGovernor(int ramMB,int cores,int shaderLevel)
    {
        // 任一指标偏低就从第 1 档起步并封顶。三项都达标才能从第 4 档开始。其余设备从第 2 档起步，最多升到第 3 档。
        bool limited=ramMB<3000 || cores<=4 || shaderLevel<35;
        bool fast=ramMB>=5500 && cores>=8 && shaderLevel>=45;
        Ceiling=limited ? 1 : fast ? 4 : 3;
        Level=limited ? 1 : fast ? 4 : 2;
        ResetSampling();
    }

    /// <summary>丢弃旧样本，留出 2 秒让渲染和帧率稳定。保留当前档位和此前延长的升档等待时间。</summary>
    public void ResetSampling()
    {
        settle=2;
        elapsed=stable=0;
        frames=slowWindows=0;
    }

    /// <summary>估算当前刷新率下可达到的帧率，作为整个采样窗口的比较基准。</summary>
    /// <param name="hz">屏幕刷新率，单位为 Hz。未知时传 0。</param>
    /// <returns>按刷新周期的整数倍折算的帧率。刷新率未知时使用目标帧率。</returns>
    public int BudgetFPS(int hz)
    {
        if(hz<=0) return TargetFPS;
        // 向上取整得到每帧等待的刷新周期数。例如 90 Hz 屏幕以 60 帧为目标时，按 45 帧评估。
        int divisor=(hz+TargetFPS-1)/TargetFPS;
        return hz/divisor;
    }

    /// <summary>记录一帧的耗时，约每 2 秒评估一次。持续掉帧时降档，长期稳定后尝试升档，每次最多调整一档。</summary>
    /// <param name="seconds">这一帧实际经过的秒数，不受游戏时间缩放影响。</param>
    /// <param name="hz">当前屏幕刷新率，单位为 Hz。</param>
    /// <returns>只有档位改变时才返回 true。预热、累计样本或维持原档时返回 false。</returns>
    public bool Tick(float seconds,int hz)
    {
        if(seconds<=0) return false;
        if(settle>0) { settle-=seconds; return false; }
        // 单帧最多计入 250 毫秒，减弱一次性卡顿的影响。连续慢帧仍会累积。
        elapsed+=Math.Min(seconds,.25f);
        frames++;
        if(elapsed<Window) return false;
        // 达成率 = 实测帧率 ÷ 可达帧率。低于 90% 连续两窗，或单窗低于 70%，就降一档。
        float ratio=frames/(elapsed*BudgetFPS(hz));
        slowWindows=ratio<.90f ? slowWindows+1 : 0;
        // 只有连续达到 98% 的窗口才累计升档时间。中途掉帧就重新计时。
        stable=ratio>=.98f ? stable+elapsed : 0;
        elapsed=0;
        frames=0;
        if(Level>0 && (slowWindows>=2 || ratio<.70f))
        {
            Level--;
            // 帧率达到上限时无法判断还有多少余量。每次降档后将下次尝试升档的等待时间翻倍，最多 180 秒。
            probeDelay=Math.Min(180,probeDelay*2);
        }
        else if(Level<Ceiling && stable>=probeDelay)
        {
            Level++;
        }
        else return false;
        ResetSampling();
        return true;
    }
}
