# 构建与验证

当前版本 1.0.6。这是 Windows / macOS 独立桌面程序，不是插件。

当前音色来源见 `Assets/sources.json`。电子鼓可运行 `tools/synthesize_electronic.py <输出目录>` 重建，需要 numpy、scipy、soundfile。原声鼓必须从用户保存的 CHUAN Drum 2.0 Kontakt 预设主输出录制，再用 `tools/prepare_chuan_capture.py <完整录音.wav> <capture-plan.json> <输出目录>` 整理，不能用单麦 WAV 代替。日常程序构建直接使用随源码保存的 17 个 WAV，不需要 Kontakt 或 Python。

## Windows

在 PowerShell 中运行 `./Build.ps1 -OutputDirectory <build-directory>`，使用 Windows 自带的 .NET Framework C# 编译器与 WPF 引用，不需要 NuGet。输出独立 EXE。运行 `EXE --self-test <check-directory>` 进行内部自动检查。

`tools/ExportPatterns.ps1` 从实际 C# RhythmLibrary 导出 `Assets/patterns.json` 和 `Assets/meters.json`，供 macOS 使用，避免手工维护两套节奏与分组。修改节奏或分组后重新导出并验证。

## macOS

需要带 Command Line Tools 的 Xcode。在真实 Mac 上运行：

```bash
bash macOS/build.sh arm64 /tmp/taptempo-arm64
bash macOS/build.sh x86_64 /tmp/taptempo-x86_64
```

每种架构在相应原生 runner 上构建与运行测试。最低部署目标 macOS 13.0。仅使用系统 AppKit、AVFoundation、CoreText 和 Swift 运行库；17 个 WAV 与共享节奏 JSON 打包在 app bundle 内。

构建包括离线音频／节奏检查、真实 AppKit 布局渲染、中文字符覆盖、基本输入状态验证、Mach-O 架构检查、ad-hoc 代码签名验证和 DMG 完整性检查。DMG 提供应用程序与 Applications 拖入入口。

本地签名用于验证包完整性，不是 Apple Developer ID 签名，不包括 Apple 公证。用户实际声卡听感、从网络下载后的 Gatekeeper 首次打开流程须在接收者机器验证。

Actions 只手动触发所需 Mac 架构，不重复云端构建 Windows。每个任务限制 8 分钟；不要在未确认剩余免费额度时重跑或开启付费。

内部诊断、截图和测试记录不放进用户桌面交付文件夹。最终交付共五个文件：`Win/` 放一个 Windows EXE，`Mac/` 放两个架构各自的 Mac DMG；外层分别放中文和英文安装 TXT，不另写完整说明书。

The user package contains five files: one Windows EXE in `Win/`, two architecture-specific Mac DMGs in `Mac/`, and separate Chinese and English installation guides in the outer folder. No separate full manual is supplied. This directory/documentation correction reuses the validated program files; it does not require rebuilding, reinstalling, changing the product version or creating a new source backup.
