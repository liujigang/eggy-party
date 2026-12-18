using System;

/// <summary>独立运行画质策略测试。用合成帧耗时模拟不同设备和负载，无需启动 Unity。</summary>
static class QualityGovernorTests
{
    /// <summary>输出通过的检查项。失败时抛出带有检查项名称的异常。</summary>
    static void Check(string name,bool pass)
    {
        if(!pass) throw new Exception(name);
        Console.WriteLine("PASS "+name);
    }

    /// <summary>向同一策略实例连续输入固定帧率的样本，保留调用前累积的状态。</summary>
    /// <param name="q">待验证的画质策略。</param>
    /// <param name="seconds">模拟的运行时长，单位为秒。</param>
    /// <param name="fps">模拟每秒实际完成的帧数。</param>
    /// <param name="hz">模拟的屏幕刷新率，默认 60 Hz。</param>
    /// <returns>这段时间内发生的档位变化次数。</returns>
    static int Run(QualityGovernor q,int seconds,int fps,int hz=60)
    {
        int changes=0;
        for(int i=0;i<seconds*fps;i++) if(q.Tick(1f/fps,hz)) changes++;
        return changes;
    }

    /// <summary>验证硬件分档、短时卡顿、持续降档、恢复升档和高刷新率屏幕的预算换算。</summary>
    static void Main()
    {
        var low=new QualityGovernor(1814,6,45);
        Check("Nexus 5X preset",low.ShortEdge==720 && low.TargetFPS==30 && low.Samples==1);
        Check("low tier cap",Run(low,90,30)==0);
        low.Tick(.55f,60);
        Check("isolated hitch",Run(low,5,30)==0);
        low.ResetSampling();
        Check("resume skips old samples",Run(low,3,10)==0);
        Check("sustained overload",Run(low,8,20)==1 && low.ShortEdge==540);
        Check("floor",Run(low,20,7)==0);
        // 首次降档后等待时间从 30 秒延至 60 秒。分段推进以确认不会过早升档。
        Check("stable recovery",Run(low,50,30)==0 && Run(low,15,30)==1 && low.ShortEdge==720);
        Check("retry backoff",Run(low,8,10)==1 && Run(low,90,30)==0);

        var mid=new QualityGovernor(4096,8,45);
        // 同样以 60 帧为目标时，90 Hz 屏幕按 45 帧评估，120 Hz 屏幕可按 60 帧评估。
        Check("90 Hz budget",mid.BudgetFPS(90)==45 && mid.BudgetFPS(120)==60 && mid.BudgetFPS(0)==60);
        Check("90 Hz promotion",Run(mid,36,45,90)==1 && mid.ShortEdge==900);
        Check("moderate overload needs two windows",Run(mid,3,52)==0 && Run(mid,3,52)==1);

        var high=new QualityGovernor(8192,8,50);
        Check("high preset",high.ShortEdge==1080 && high.Samples==2 && high.TargetFPS==60);
        Check("disable MSAA",Run(high,5,30)==1 && high.Samples==1 && high.ShortEdge==900);
        Check("drop to 30 fps",Run(high,12,30)==2 && high.TargetFPS==30 && high.ShortEdge==720);
        Check("unknown hardware",new QualityGovernor(0,0,0).Ceiling==1);
    }
}
