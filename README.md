<div align="center">
  <img src="assets/preview.png" width="80" alt="DuetOrb">
  <h1>DuetOrb</h1>
  <p>桌面只留一颗小球。点开，查看 Codex 与 DeepSeek Harness 的一问一答。</p>
  <p>A quiet Windows desktop viewer for Codex and DeepSeek Harness exchanges.</p>
  <a href="https://github.com/xushikevi/DuetOrb/releases/latest">下载 Windows 便携版</a> · <a href="#从源码构建">从源码构建</a> · <a href="LICENSE">MIT</a>
</div>

## 预览

<p align="center">
  <img src="assets/dark.png" width="46%" alt="夜色主题，示例问答">
  <img src="assets/light.png" width="46%" alt="浅色主题，示例问答">
</p>

截图使用虚构问答。面板默认收起，收到新记录也不会自动弹出。悬浮球静止时停止动画，面板隐藏时停止轮询。

## 快速体验

适用于带 .NET Framework 4.8 的 Windows 10 / 11。界面为简体中文。下载并解压便携包，双击 `Board.exe`。首次启动时，屏幕右侧会出现一个直径约 40 个逻辑像素的圆球。

在解压目录中打开 PowerShell，运行下面的命令即可写入一条本地示例，无需 API 密钥。

```powershell
.\Invoke-DeepSeek.ps1 -Demo
```

| 操作 | 效果 |
| --- | --- |
| 单击圆球 | 打开或收起面板 |
| 拖动圆球 | 靠近边缘松开时吸附，下次启动恢复位置 |
| 右键圆球 | 切换深浅主题、选择闲置不透明度或退出 |
| 点击日期栏或按 Ctrl+H | 从最近 100 个记录文件中选择一条 |
| 点击提问或回复右侧的「复制」 | 复制对应原文 |
| 点击图钉 | 切换窗口时保持展开 |
| 按 Esc 或点击 × | 收起面板，保留圆球 |

## 接入实际协作

DuetOrb 只展示通过配套脚本或兼容工具写入的记录。它不会读取其他聊天窗口、自动调用模型或同步账户历史。这个社区项目独立于 OpenAI 和 DeepSeek。

1. 按 [DeepSeek Harness](https://github.com/deepseek-ai/deepseek-harness) 的说明配置自己的模型服务，确保 PowerShell 在 PATH 中能找到可信的 `dsh.ps1` 或 `dsh.exe`，且该版本支持 `--profile headless`。
2. 在脚本目录运行下面的示例。由 Codex 调用时，也可把同一条命令写进自己项目的协作流程，按需传入经过筛选的问题和简短主题。

```powershell
$question = '请仅根据这段文字复核措辞。将“可能改善”改成“一定改善”会改变含义吗？'
.\Invoke-DeepSeek.ps1 -Topic '措辞复核' -Question $question
```

脚本从一个临时目录启动 Harness，先写入等待状态，结束时更新同一条记录并返回答复。调用真实模型可能产生费用。临时目录不能隔离 Harness 的权限。具体网络访问、工具调用与会话留存取决于你的 Harness 配置。不要传入密钥或不宜外发的内容。

### 本地数据

- 设置保存在 `%LOCALAPPDATA%\CodexDeepSeekBoard`。该目录下的 `exchanges` 以明文 JSON 保存主题、提问、回复、时间、进程标识与错误消息。最近 100 条是界面显示范围，旧文件会保留。
- 看板本身没有联网功能。问题作为进程参数传给 Harness，可能出现在本机进程信息中。复制内容会进入系统剪贴板。
- 退出后可以单独清理不需要的记录。请勿将记录目录、模型配置或私密截图附在公开 Issue 中。

## 从源码构建

在 64 位 Windows 的项目根目录使用 PowerShell。构建使用 .NET Framework 自带的 C# 编译器，不需要下载 NuGet 包。

```powershell
.\build.ps1
.\build\Board.exe
```

测试使用模拟数据，界面测试会短暂显示测试窗口。运行前请确保当前桌面可交互。

```powershell
.\build.ps1 -Test
.\tests\TestBridge.ps1
```

目前界面采用系统 DPI。不同缩放比例的多显示器之间移动时，清晰度可能变化。便携版没有代码签名。

## 设计参考

[ModernFlyouts](https://github.com/ModernFlyouts-Community/ModernFlyouts) 的紧凑浮窗、[x-hub](https://github.com/dckxx/x-hub/blob/master/CONTEXT.md) 的完整贴边和 [OrbitStart](https://github.com/xuxinxi14/OrbitStart) 的透明度控制提供了交互灵感。圆球与界面使用 C#、WinForms 和 GDI+ 绘制，无需安装这些项目。
