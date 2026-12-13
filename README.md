# FastBoost

> Windows 进程加速器 · 绿色免安装 · 单文件 140KB · 不注入、不改内存

给指定的程序提进程优先级、绑 CPU 核心、关掉 Windows 电源节流、清工作集；还能用 ETW 实测它的**帧数 / 帧时间 / 1% Low**，用数据看加速到底有没有用。

![界面](docs/界面.png)

![帧数结果](docs/帧数结果.png)

## 它做什么

| 能力 | 说明 |
| --- | --- |
| 进程优先级 | 普通 / 高于正常 / 高，`SetPriorityClass` |
| CPU 绑核 | 逐个逻辑核勾选，`SetProcessAffinityMask`，可只跑大核 |
| 内存工作集清理 | `EmptyWorkingSet`，把闲置页还给系统 |
| IO 优先级 | `NtSetInformationProcess(ProcessIoPriority)` |
| 关闭电源节流 | `SetProcessInformation(ProcessPowerThrottling)`，避免后台被降频 |
| 阻止睡眠 / 熄屏 | `SetThreadExecutionState` |
| 高性能电源覆盖 | `PowerSetActiveOverlayScheme`，停止加速时自动撤销 |
| 未运行自动启动 | 点加速时若目标没跑，先拉起再套规则 |
| 帧数实测 | 调 PresentMon 采 5 秒，出平均 FPS、平均帧时间、1% Low、最差帧，并画帧时间折线，支持与上一次结果对比 |

规则按程序分别保存到 `rules.json`，可直接用记事本改。

## 它不做什么

**不注入 DLL、不改游戏内存、不改时间流速、不需要驱动、不常驻后台。** 所以它不会被反作弊当成外挂，也不能当"变速齿轮"用。加速只作用于操作系统的调度层。

## 运行环境

- Windows 10 / 11（64 位）
- .NET Framework 4.8（Win10 1803 起系统自带，无需额外下载）
- 提升别的进程的优先级需要管理员权限，程序清单里已声明 `requireAdministrator`

## 快速开始

1. 下载 Release 里的压缩包，解压到任意目录
2. 双击 `FastBoost.exe`，UAC 弹窗选「是」
3. 左侧「＋ 添加 EXE」选一个程序，或「从进程添加」
4. 右侧调规则 → 点「一键加速」
5. 想看效果，勾选「加速后自动测帧数」，会弹帧数结果窗口

## 帧数测试依赖

帧数不是系统 API 能直接查的，本项目通过 **Intel PresentMon**（MIT 协议）的 ETW 事件流获取每个程序的 Present 帧。

- 下载：https://github.com/GameTechDev/PresentMon/releases
- 把 `PresentMon.exe` 放到 `FastBoost.exe` 同目录，或放到 `工具\PresentMon.exe`
- 找不到时程序会提示"测不了帧数"，其余功能不受影响

等效命令：

```
PresentMon.exe --process_name 目标.exe --timed 5 --terminate_after_timed --output_file out.csv --no_console_stats
```

## 自己编译

不需要 Visual Studio，也不需要 .NET SDK，用 Windows 自带的 C# 编译器就行：

```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe `
  /target:winexe /platform:anycpu /optimize+ /codepage:65001 `
  /win32icon:src\app.ico /win32manifest:src\app.manifest `
  /out:发布\FastBoost.exe src\*.cs
```

或者直接跑：

```powershell
.\build.ps1
```

## 目录结构

```
src/            源码（C#，无第三方依赖）
  Program.cs        入口
  MainForm.cs       主界面与加速流程
  BoostEngine.cs    各项加速规则的实现（Win32 调用）
  Native.cs         P/Invoke 声明
  Rules.cs          规则模型与 rules.json 读写
  ProcessPicker.cs  从运行中的进程添加
  ResultForm.cs     帧数结果窗口与帧时间折线图
  app.manifest      管理员权限 + DPI 感知
build.ps1       一键编译打包
tools/          PresentMon.exe 放这里（不纳入版本库，需自行下载）
docs/           截图
```

## 已知限制

- **提优先级的收益有限**：只在 CPU 被别的程序抢占时有用，游戏自己占满 CPU 时接近 0。真正容易见效的是绑核和关电源节流。
- **只对已经运行的进程生效**，且程序退出重启后优先级会回到默认。
- **帧数采样有 6–8 秒开销**（5 秒采集 + ETW 会话建立/拆除），期间请让目标程序在前台。
- **目标没有 3D 交换链时采不到数据**（纯 GDI 程序、部分 UWP 应用），会提示"没采到帧"，此时请换个程序或确认它确实在渲染。
- 个别带内核级反作弊的游戏可能拦截"修改其他进程优先级"这类操作，表现为日志里出现错误码。

## 许可

本项目代码采用 [MIT](LICENSE)。

帧数采集使用 Intel [PresentMon](https://github.com/GameTechDev/PresentMon)（MIT），该二进制不在本仓库内提供，请按其发布页自行下载。其版权归 Intel 及贡献者所有。

## 免责声明

软件按"原样"提供，不附带任何明示或暗示担保。修改进程优先级、CPU 亲和性、电源计划属于系统级操作，请自行判断风险。
