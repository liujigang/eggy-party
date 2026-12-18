#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
mkdir -p build
# 从项目配置读取 Unity 版本。安装位置不同时可通过 UNITY_EDITOR 指定可执行文件。
version=$(awk '/^m_EditorVersion:/ {print $2; exit}' ProjectSettings/ProjectVersion.txt)
UNITY_EDITOR="${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}"
if [[ ! -x "$UNITY_EDITOR" ]]; then
  echo "Unity $version not found. Set UNITY_EDITOR to the editor executable." >&2
  exit 1
fi
case "${1:-android}" in
  android) method=Android; platform=Android; export PLAZA_ARM64="${PLAZA_ARM64:-1}" ;;
  ios) method=IOS; platform=iOS ;;
  mac) method=Mac; platform=OSXUniversal ;;
  test) method=MacTest; platform=OSXUniversal; mkdir -p build/Test ;;
  quality-test)
    # 仅编译画质策略与测试入口，使用 Unity 自带的 Mono 运行，无需启动编辑器。
    mono_bin="$(dirname "$UNITY_EDITOR")/../MonoBleedingEdge/bin"
    "$mono_bin/mcs" -out:build/QualityGovernorTests.exe Assets/Plaza/QualityGovernor.cs scripts/QualityGovernorTests.cs
    exec "$mono_bin/mono" build/QualityGovernorTests.exe ;;
  *) echo "Usage: $0 [android|ios|mac|test|quality-test]" >&2; exit 2 ;;
esac
log="$PWD/build/$method.log"
# 将命令行目标映射到 PlazaBuild 的静态方法，构建失败时输出日志末尾。
"$UNITY_EDITOR" -batchmode -quit -projectPath "$PWD" -buildTarget "$platform" \
  -executeMethod "PlazaBuild.$method" -logFile "$log" || { tail -100 "$log"; exit 1; }
echo "Build finished. See $log"
if [[ "$method" == MacTest ]]; then
  cd build/Test
  # 开发包收到 -plaza-test 后才会执行场景测试。退出码和日志中的失败数都要检查。
  ./蛋仔派对.app/Contents/MacOS/蛋仔派对 -batchmode -plaza-test -logFile "$PWD/Smoke.log" \
    || { tail -100 Smoke.log; exit 1; }
  grep -F "SMOKE failures 0" Smoke.log || { tail -100 Smoke.log; exit 1; }
fi
