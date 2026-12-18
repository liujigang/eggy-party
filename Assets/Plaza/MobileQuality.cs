using UnityEngine;

/// <summary>把画质策略应用到移动端摄像机。只缩放三维场景，界面和触摸仍使用屏幕坐标。</summary>
internal sealed class MobileQuality
{
    readonly Camera camera;
    readonly QualityGovernor policy;
    // 为空时摄像机直接输出到屏幕。有纹理时由 Present 在界面之前绘制场景。
    RenderTexture world;
    int width,height,refresh;
    float nextRefreshCheck;

    /// <summary>读取设备配置，创建画质策略并立即应用初始档位。</summary>
    /// <param name="camera">负责绘制三维场景的摄像机。</param>
    public MobileQuality(Camera camera)
    {
        this.camera=camera;
        policy=new QualityGovernor(SystemInfo.systemMemorySize,SystemInfo.processorCount,SystemInfo.graphicsShaderLevel);
        // 关闭全局抗锯齿和摄像机 HDR，改由场景纹理按档位单独决定 MSAA 采样数。
        QualitySettings.antiAliasing=0;
        camera.allowHDR=false;
        Debug.Log($"MobileQuality gpu={SystemInfo.graphicsDeviceName} ram={SystemInfo.systemMemorySize}MB cores={SystemInfo.processorCount} ceiling={policy.Ceiling}");
        Apply();
    }

    /// <summary>恢复前台、尺寸变化或纹理失效后重置统计，并安排下一次更新重新检查渲染目标。</summary>
    public void Resume()
    {
        policy.ResetSampling();
        // 宽度为 0 表示配置失效。等屏幕尺寸有效后再分配纹理。
        width=0;
    }

    /// <summary>每帧检查屏幕和纹理状态，将真实帧耗时交给画质策略。仅在配置失效或档位变化时重新应用。</summary>
    public void Tick()
    {
        if(Screen.width!=width || Screen.height!=height || (world && !world.IsCreated()))
            Resume();
        // 可变刷新率屏幕在尺寸不变时也可能切换刷新率。仅当可达帧率改变时清空旧样本。
        if(Time.unscaledTime>=nextRefreshCheck)
        {
            int hz=ReadRefresh();
            if(policy.BudgetFPS(refresh)!=policy.BudgetFPS(hz)) policy.ResetSampling();
            refresh=hz;
        }
        // 配置失效时直接重建，避免把恢复前台或旋转屏幕的耗时记入性能样本。
        if(width==0 || policy.Tick(Time.unscaledDeltaTime,refresh))
            Apply();
    }

    /// <summary>读取并取整当前屏幕刷新率，安排两秒后再次轮询。</summary>
    /// <returns>显示器报告的刷新率，单位为 Hz。</returns>
    int ReadRefresh()
    {
        nextRefreshCheck=Time.unscaledTime+2;
        return Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
    }

    /// <summary>设置目标帧率，按屏幕比例计算场景尺寸，并根据设备支持的采样数复用或重建渲染纹理。原生分辨率且无需 MSAA 时直接输出到屏幕。</summary>
    void Apply()
    {
        if(Screen.width<1 || Screen.height<1) return;
        width=Screen.width;
        height=Screen.height;
        refresh=ReadRefresh();
        Application.targetFrameRate=policy.TargetFPS;
        // 按短边等比例缩放。缩放系数不超过 1，避免在小屏幕上额外放大渲染。
        float scale=Mathf.Min(1,policy.ShortEdge/(float)Mathf.Min(width,height));
        int w=Mathf.RoundToInt(width*scale),h=Mathf.RoundToInt(height*scale);
        var descriptor=new RenderTextureDescriptor(w,h,RenderTextureFormat.ARGB32,24);
        if(policy.Samples>1)
        {
            descriptor.msaaSamples=policy.Samples;
            // 设备支持的采样数还取决于纹理格式。用查询结果决定是否真正启用 MSAA。
            descriptor.msaaSamples=Mathf.Max(1,SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));
        }
        int samples=descriptor.msaaSamples;
        // 原生分辨率且无需 MSAA 时直接渲染，省去离屏纹理和一次全屏绘制。
        bool direct=w==width && h==height && samples==1;
        if(world && (direct || world.width!=w || world.height!=h || world.antiAliasing!=samples || !world.IsCreated()))
            Release();
        if(!direct && !world)
        {
            world=new RenderTexture(descriptor) { name="Plaza world",filterMode=FilterMode.Bilinear };
            if(world.Create()) camera.targetTexture=world;
            else
            {
                // 创建失败时断开摄像机与纹理的绑定，保证场景仍能直接显示在屏幕上。
                Release();
                Debug.LogWarning("MobileQuality render target unavailable, using screen");
            }
        }
        camera.allowMSAA=world && world.antiAliasing>1;
        Debug.Log($"MobileQuality level={policy.Level} scene={camera.pixelWidth}x{camera.pixelHeight} ui={width}x{height} samples={(world ? world.antiAliasing : 1)} target={policy.TargetFPS} refresh={refresh}");
    }

    /// <summary>在 OnGUI 的重绘阶段将场景纹理铺满屏幕。调用方随后绘制原分辨率的界面。</summary>
    public void Present()
    {
        if(world && Event.current.type==EventType.Repaint)
            GUI.DrawTexture(new Rect(0,0,width,height),world,ScaleMode.StretchToFill,false);
    }

    /// <summary>先将摄像机切回屏幕，再释放显存并销毁纹理对象。没有纹理时可安全重复调用。</summary>
    public void Release()
    {
        if(!world) return;
        if(camera) camera.targetTexture=null;
        world.Release();
        Object.Destroy(world);
        world=null;
    }
}
