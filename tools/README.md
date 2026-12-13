# tools 目录

帧数测试需要 **PresentMon.exe**，它不随本仓库分发（保持仓库干净，也不代替上游分发二进制）。

## 获取方式

1. 打开 https://github.com/GameTechDev/PresentMon/releases
2. 下载最新版的 `PresentMon-x.y.z-x64.exe`
3. 重命名为 `PresentMon.exe`，放到本目录

FastBoost 会在以下两个位置查找它：

```
FastBoost.exe 同目录\PresentMon.exe
FastBoost.exe 同目录\工具\PresentMon.exe
```

## 说明

- PresentMon 由 Intel 维护，MIT 协议
- 它通过 ETW 订阅图形内核的 Present 事件，**不注入目标进程**，对反作弊友好
- 没有它时，加速功能照常可用，只是"测帧数"会提示缺少组件
