# 蛋仔派对

本工程从 Party（Unity 6.3）移植到 **Unity 2022.3.62f3 LTS**。横屏、离线、单人第三人称 3D 广场。开局即可自由探索，可与 17 位精灵交谈、追随 12 只巡游小精灵，还可以收集 16 颗星。计数只保留到退出应用。

## 开始游戏

- 在 Unity Hub 中添加包含 `Assets`、`Packages` 和 `ProjectSettings` 的工程目录，选择 Unity 2022.3.62f3 打开。
- 双击 `Assets/Plaza/CloudPlaza.unity`，按 Play。编辑状态下只有「蛋仔派对」入口物体，进入游戏后才生成广场、角色、相机和界面。
- 在 Mac 上也可以直接运行构建后的 `build/蛋仔派对.app`。Android 测试包为 `build/蛋仔派对.apk`。

## 操作

| 动作 | 手机 | Mac 键鼠 |
| --- | --- | --- |
| 移动 | 左半屏按下后拖动 | WASD |
| 旋转镜头 | 右半屏空白处拖动 | 鼠标左键拖动 |
| 跳跃 | 橙色向上箭头 | 空格 |
| 翻滚 | 蓝色旋转箭头 | Shift 或 R |
| 对话与翻页 | 靠近后点「对话」，再点屏幕 | E 或 F，也可点击提示 |
| 乘坐与下车 | 点屏幕下方的乘坐或下车按钮 | E 或 F |
| 取消对话 | 系统返回键（如有） | Esc |
| 回到出生点 | 右上角房子 | H 或 Home |

走到足球旁可以踢球。踩红色弹跳垫起飞，紫色平台会带着角色旋转。左侧台阶需要跳跃攀登。登顶后走入滑梯中央会自动下滑。掉出岛外会复活，已拾取的星星保留。

## 探索路线

广场可走半径约 35.85 米。原来的 8 颗星仍在中心游乐区，新增的 8 颗星在橙色环形步道上。中心许愿星可以用 10 颗星兑换一次 12 秒的随机祝福。左上角数字表示当前持有量和全岛总量，兑换后持有量会下降。

- 从出生点向右前方走，红白条纹顶棚下是 6 匹起伏的旋转木马。再往前走到摩天轮靠广场中心一侧的底座，可搭乘最低处的座舱。乘坐时拖动镜头可以看风景，随时点「下车」回到地面。
- 北侧、西侧和东南侧步道外各有一座彩色风车。
- 出生点右前方的气球邮差可以让你在 8 秒内缓慢落下。试试对话后踩上弹跳垫。
- 中心区有许愿星、风锋、麦麦和夜曲。夜曲可以让 14 米内的精灵一起跳舞。转盘附近有闪拍和卷角铃。
- 滑梯西侧有薄荷医生，可以给兔子换色。高台上找观星员，台后找萝卜爷爷。小搬运工会在东南侧送货。
- 沿环形路可遇见草莓列车长。对话后跟着它绕岛跑一圈。沿路还可以找到桃花公主、金豆掌柜、泡泡巡官、墨点和金铃狮。
- 对话期间暂停移动，点按可补全当前句或翻页。对话结束后获得的临时效果显示在左上角，新效果会替换旧效果。冷却期间再次交谈只会收到简短回复。12 只小精灵在步道内侧飞行，不参与对话。

## 工程

场景与项目设置由 Unity 2022.3.62f3 生成。足球物理使用该版本的 `Rigidbody.velocity`、`drag`、`angularDrag` 和 `PhysicMaterial`。工程保留内置渲染管线、自定义着色器和传统输入 API。若手动改变 Active Input Handling，需启用 Input Manager。

- Assets/Plaza/Plaza.cs 负责角色、镜头、设施互动和音效。
- Assets/Plaza/Fairground.cs 管理风车、旋转木马、摩天轮和座位。
- Assets/Plaza/Island.cs、Shapes.cs、Bunny.cs 负责程序化建模和关卡布局。
- Assets/Plaza/PlazaInput.cs 负责多点触控、键鼠和 HUD。
- Assets/Plaza/NpcCatalog.cs 管理角色位置、对白和行为。NpcDirector 统一驱动 NpcActor、NpcBody 与 NpcHud。外环路径和碰撞半径在 Island 中配置。
- 中文对话使用 Noto Sans CJK SC 子集。字体和许可在 Assets/Plaza/Resources/NpcFont.otf 和 NpcFont-License.txt。添加新对白时要同步补充字形。缺失字体时界面回退为英文。
- Assets/Editor/PlazaBuild.cs 负责场景及构建设置。
- Assets/Plaza/PlazaSmoke.cs 只在桌面开发构建中启用。`./scripts/build.sh test` 构建独立测试版，自动验证角色移动、物理、收集、对话和乘坐等行为。日志和截图在 `build/Test/`，通过时会输出 `SMOKE failures 0`。

## 手机自适应画质

Android 和 iOS 启动时，`Assets/Plaza/QualityGovernor.cs` 按 Unity 报告的内存、CPU 核数和着色器能力选择起始档。运行时根据游戏帧耗时调整，不需要 Root、机型名单或联网。编辑器和桌面版保留原来的 60 FPS 和 2× MSAA 设置。

| 档位 | 3D 短边上限 | 目标 FPS | 3D 抗锯齿 |
| --- | ---: | ---: | --- |
| 0 | 540 px | 30 | 关闭 |
| 1 | 720 px | 30 | 关闭 |
| 2 | 720 px | 60 | 关闭 |
| 3 | 900 px | 60 | 关闭 |
| 4 | 1080 px | 60 | 支持时使用 2× MSAA |

- 内存低于 3000 MB、CPU 不超过 4 核或 graphicsShaderLevel 低于 35，任一项满足就从 1 档开始，最高 1 档。
- 内存至少 5500 MB、CPU 至少 8 核且 graphicsShaderLevel 至少 45，从 4 档开始，最高 4 档。
- 其他手机从 2 档开始，最高 3 档。硬件分档是初始估计，适合根据实际机型测试继续校准。

启动、切档、画面尺寸变化和从后台恢复后先预热 2 秒，再逐个统计 2 秒窗口。连续两个窗口低于有效目标的 90%，或单个窗口低于 70%，降一档。达到目标的 98% 并持续稳定后再试升一档。初始等待 30 秒，每次降档后等待时间翻倍，最多 180 秒。目标帧率按刷新率可整除的频率估算，例如 90 Hz 屏的 60 FPS 档按 45 FPS 判断。实际帧率仍受硬件和温控影响。

`Assets/Plaza/MobileQuality.cs` 按屏幕比例渲染 3D，不超过当前屏幕像素。仅在需要缩放或多重采样时使用独立的 RenderTexture。摇杆、文字和对话按屏幕分辨率绘制。NPC 提示使用归一化视口坐标定位。手机上的外围风景按角度分成 12 组，方便相机剔除视野外的模型。

用 `adb logcat -s Unity | grep MobileQuality` 查看档位、场景尺寸、UI 尺寸、每像素采样点数和目标帧率。刷新率每 2 秒复查一次。移动端目标帧率的取整规则见 [Unity 2022.3 帧率文档](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Application-targetFrameRate.html)。3D 输出使用 [Camera.targetTexture](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Camera-targetTexture.html)，[RenderTexture.antiAliasing](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/RenderTexture-antiAliasing.html) 为 1 表示不使用 MSAA。

## macOS 命令行构建

关闭当前工程的编辑器。脚本从 `ProjectSettings/ProjectVersion.txt` 读取版本，默认使用 Unity Hub 安装的对应编辑器和移动端模块。可通过环境变量 UNITY_EDITOR 指定 Unity 可执行文件完整路径。

| 命令 | 产物 |
| --- | --- |
| `./scripts/build.sh mac` | `build/蛋仔派对.app` |
| `./scripts/build.sh test` | `build/Test/Smoke.log` 和场景截图 |
| `./scripts/build.sh quality-test` | 用 Unity 自带的 Mono 验证画质选择、升降档和刷新率判断 |
| `./scripts/build.sh android` | `build/蛋仔派对.apk` |
| `PLAZA_ANDROID_TEST=1 ./scripts/build.sh android` | `build/蛋仔派对-adaptive.apk`，独立包名 `com.ljg.eggyparty.adaptive`，可与原版共存 |
| `./scripts/build.sh ios` | `build/iOS/` 下的 Xcode 工程 |

各平台的应用标识为 `com.ljg.eggyparty`。使用 ADB 安装并启动 Android 测试包可执行以下命令。

```sh
adb install -r build/蛋仔派对.apk
adb shell monkey -p com.ljg.eggyparty -c android.intent.category.LAUNCHER 1
```

Android 最低支持 API 26，目标 API 跟随 Unity 中已安装的 SDK。默认使用 IL2CPP 和 ARM64，需 Android Build Support、SDK、NDK 及 OpenJDK。可在支持 32 位的测试机上使用 `PLAZA_ARM64=0 ./scripts/build.sh android` 构建 ARMv7 Mono 版本。APK 是本地测试签名，未配置商店签名。

iOS 最低部署版本为 15.0。需要安装匹配的 iOS Build Support，生成 Xcode 工程后在 Xcode 配置自己的 Team 和签名。
