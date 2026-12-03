# 拍速节拍器（Qing Tap Tempo）

Qing Audio / Ziqing Gu · 1.0.6

## 1. 产品介绍 / About the product

写歌时在工程里打开，一时想不起这首歌该用什么 BPM，就用手打几下，迅速把拍速找出来。比如脑子里已经有一句副歌，就照着自己想唱的速度哼，边哼边按空格键；打出 BPM 后点播放，跟着鼓再唱一遍，觉得这句唱着舒服，就把这个 BPM 填进工程接着写。

平时练琴也能用：可选普通节拍音、电子鼓或原声架子鼓；想练五拍，鼓就按「三加二」打，练七拍就按「四加三」打。

1.0.6 已完成鼓组音色替换：电子鼓采用从零合成的音色，原声架子鼓采用作者在工作室录制的川鼓（CHUAN Drum）采样，通过已保存的 Kontakt 预设导出完整混合声音。所有声音随程序内嵌，使用时无需安装 Kontakt 或另带采样包。

Qing Tap Tempo helps you find a song's tempo while writing: hum a phrase, tap Space along with it, then play a click or drum groove and try the phrase again. Once the tempo feels right, use that BPM in your music project. It also works for practice, with grouped meters such as 3+2 in five beats and 4+3 in seven beats.

Version 1.0.6 includes original synthesized electronic drums and the author's studio-recorded CHUAN acoustic drums, rendered through the saved Kontakt preset. All sounds are bundled; Kontakt and external sample packs are not required to run the app.

独立运行，可与 DAW 工程同时使用。支持 Windows、Apple Silicon Mac 和 Intel Mac。

A standalone app for Windows, Apple Silicon Mac and Intel Mac; run it alongside your DAW.

![Mac 版界面 / macOS interface](docs/images/macOS.png)

## 2. 许可证 / License

### ⚠️ 禁止商业使用 / NO COMMERCIAL USE

**Qing Audio 非商业源码共享许可证 1.0 / Qing Audio Non-Commercial Source-Share License 1.0**

**本项目源码公开，但不属于 OSI 认可的开源软件。 / Source is available, but this is not OSI-approved open-source software.**

> **禁止任何商业使用。** 仅允许个人、学习、教育、研究、评估、爱好及其他非商业用途。发布原版、二进制版或修改版时，必须同时免费公开完整对应源代码，保留作者、版权和许可证声明，醒目标明原项目名称、作者、来源链接、修改者、修改日期及修改内容，并使整个修改版继续采用同一许可证。完整条款见 [LICENSE](LICENSE)。
>
> **NO COMMERCIAL USE.** Use is permitted only for personal, educational, research, evaluation, hobby, charitable, and other non-commercial purposes. Any distributed original, binary, or modified version must provide the complete corresponding source without charge, preserve authorship, copyright, and license notices, prominently identify the original project, author, source URL, modifier, date, and changes, and license the entire modified work under the same terms. See [LICENSE](LICENSE).
>
> 许可证政策变更与后续 AI 维护说明见 [LICENSE_POLICY_CHANGE.md](LICENSE_POLICY_CHANGE.md)。 / See [LICENSE_POLICY_CHANGE.md](LICENSE_POLICY_CHANGE.md) for the policy record and future AI maintenance instructions.

## 3. 最新版本下载与安装说明 / Latest downloads and installation

**1.0.6 · 2026-12-04 · 首个公开 GitHub Release / First public GitHub Release**

**[下载最新版 / Download latest](https://github.com/Ziqing-Gu/QingTapTempo/releases/latest)**

| 系统 / Platform | 软件格式 / App format | 下载文件 / Download |
| --- | --- | --- |
| Windows / .NET Framework 4.8+ | 独立程序 / Standalone EXE | [QingTapTempo-1.0.6-Windows.exe](https://github.com/Ziqing-Gu/QingTapTempo/releases/download/v1.0.6/QingTapTempo-1.0.6-Windows.exe) |
| Apple Silicon Mac / M 系列 | 原生 App，DMG 拖入安装 / Native app in DMG | [QingTapTempo-1.0.6-macOS-arm64.dmg](https://github.com/Ziqing-Gu/QingTapTempo/releases/download/v1.0.6/QingTapTempo-1.0.6-macOS-arm64.dmg) |
| Intel Mac / x86_64 | 原生 App，DMG 拖入安装 / Native app in DMG | [QingTapTempo-1.0.6-macOS-x86_64.dmg](https://github.com/Ziqing-Gu/QingTapTempo/releases/download/v1.0.6/QingTapTempo-1.0.6-macOS-x86_64.dmg) |
| 安装说明（中文版） | TXT | [下载中文安装说明](https://github.com/Ziqing-Gu/QingTapTempo/releases/download/v1.0.6/QingTapTempo-1.0.6-Guide-ZH.txt) |
| Installation Guide (English) | TXT | [Download the English installation guide](https://github.com/Ziqing-Gu/QingTapTempo/releases/download/v1.0.6/QingTapTempo-1.0.6-Guide-EN.txt) |

本地交付目录 / Local distribution layout:

```text
拍速节拍器 1.0.6/
├─ 拍速节拍器 1.0.6 安装说明（中文版）.txt
├─ Qing Tap Tempo 1.0.6 Installation Guide (English).txt
├─ Win/
│  └─ QingTapTempo-1.0.6-Windows.exe
└─ Mac/
   ├─ QingTapTempo-1.0.6-macOS-arm64.dmg
   └─ QingTapTempo-1.0.6-macOS-x86_64.dmg
```

共五个文件。中英文安装说明分别提供，不另附完整说明书。 / Five files, with separate Chinese and English installation guides; no separate full user manual.

Windows 双击 EXE。Mac 需要 macOS 13 或更新版本，根据芯片只下载一个 DMG，打开后把 App 拖入 Applications；首次打开方式请看对应语言的安装 TXT。Mac 采用本地完整性签名，尚未进行 Apple 公证。

On Windows, run the EXE. On macOS 13 or later, choose one DMG matching your processor and drag the app into Applications. The Mac apps are ad-hoc signed and not notarized; first-launch instructions are in the separate Chinese and English installation guides.

GitHub 自动生成的 **Source code (zip) / Source code (tar.gz)** 是源码，不是可直接运行或安装的程序。 / GitHub's automatic source archives are source code, not installable applications.

验证：Windows 910 项通过；两种 Mac 架构各 843 项通过，均为 0 失败。复用已验证的 Windows 与 Intel 程序；Intel 包仅更新公开许可和说明，程序机器码保持一致。Mac 接收者实际声卡及下载后的首次打开流程尚未实测。

Validation: Windows passed 910 checks; each Mac architecture passed 843, with zero failures. Previously validated Windows and Intel program code is reused; the Intel package only updates public documentation and license files, with unchanged machine code. Recipient Mac hardware and the first launch after downloading have not been tested.

[开发构建说明 / Build instructions](docs/BUILD.md)

## 4. 逐版本更新记录 / Version history

### 1.0.6 — 2026-12-04

- 六个电子鼓声改为本项目从零合成，不使用第三方录音。
- 原声鼓改用用户工作室自录的 CHUAN Drum 2.0，通过 Kontakt 的已保存预设导出完整混合声音，保留内部麦克风及处理设置。
- 替换全部 17 个内嵌音色并重新平衡四种模式的播放电平。四种节奏型、1–12 拍和奇数拍分组保持不变。
- 首次公开完整源码与新版成品，采用 Qing Audio 非商业源码共享许可证；早期音色及程序未纳入公开仓库。

Replaces all 17 embedded sounds with six original synthesized electronic drums and eleven renders of the owner's saved CHUAN Drum 2.0 Kontakt preset. Retains the preset microphone mix and processing, rebalances groove levels, and preserves all existing rhythms and meter groups.

First public source and binary distribution under the Qing Audio Non-Commercial Source-Share License. Earlier sound banks and binaries are excluded from the public repository.

交付整理：按 Win/Mac 分类成品，补齐独立中英文安装说明；三个程序文件及其版本保持一致。

Distribution correction: groups the apps into Win/Mac folders and provides separate Chinese and English installation guides. All three program files and their version remain unchanged.

### 1.0.5 Stable — 2026-11-05

- 按用户给定的口令重新编排四种鼓组：5 拍为 3+2，7 拍为 4+3，9 拍为 3+3+3，11 拍为 4+4+3。
- 底鼓与军鼓体现各组的“咚／哒”位置；小节首拍、组首拍和弱拍分层，经典节拍音也提供分组重音。
- 界面显示实际分组，并在拍灯之间加入组间距。原有四拍及其他未涉及拍数的节奏事件保持一致。
- 仓库按用户要求从个人账号转移至 Qing-Audio 组织，继续保持 Private。

Rearranges all four drum grooves into the requested 3+2, 4+3, 3+3+3 and 4+4+3 phrases for 5, 7, 9 and 11 beats. Kick/snare placement, grouped click accents and visual spacing follow the musical groups. Other meters retain their event data. The existing private repository has moved to the Qing-Audio organization.

### 1.0.4 Stable — 2026-11-05

- 每小节拍数补齐为 1–12 的全部整数，经典节拍音、两种电子鼓和两种原声架子鼓均适用。
- 新增 5、7、9、10、11、12 拍选择；循环、首拍强调、拍灯和切换行为同步支持。
- 为两位数拍数调整选择框宽度，并检查 Windows 与 Mac 的 12 拍布局。

All integer bar lengths from 1 through 12 are now available for the click and all four drum grooves. Adds 5, 7, 9, 10, 11 and 12-beat selections with matching loop lengths, accents and beat indicators. The selectors accommodate two-digit values on Windows and macOS.

### 1.0.3 — 2026-11-05

- 电子鼓与原声架子鼓均支持每小节 1、2、3、4、6、8 拍；鼓点、首拍强调和拍灯跟随所选拍数。
- 切换音色保留拍数；播放中更改拍数会从第一拍重新开始。原有四拍节奏保持完全一致。
- Windows 与两种 Mac 架构同步更新，中文说明补充拍数操作。

All four drum grooves now support 1, 2, 3, 4, 6 and 8 beats per bar. Groove events, downbeat accents and beat indicators follow the selected meter. Sound changes retain the meter; meter changes restart at the downbeat. Original four-beat audio is preserved.

### 1.0.2 Stable — 2026-11-05

- 新增 Apple Silicon 与 Intel 的 macOS 原生应用，使用系统中文字体、等宽数字及自适应布局。
- 两个平台共用导出的节奏事件和相同的 17 个内嵌音色；Mac 变速只改变触发时间，不改变采样音高。
- 新增 Mac 版本选择、安装、首次打开、常见系统提示及操作方法的中文 TXT 说明。
- 按用户新指令保持私有，仅供两人使用。

Adds native Apple Silicon and Intel macOS applications, system Chinese typography, shared groove data and embedded samples, and a Chinese installation and usage guide. The project remains private for two users.

### 1.0.1 — 2026-11-04

加入两种电子和两种原声鼓的两小节循环、17 个内嵌音色、固定音高的节奏变速，以及模式切换。此前 Windows 交付通过 185 项自动检查；未执行 macOS 构建。

Added four two-bar drum grooves, 17 embedded samples, pitch-preserving tempo changes, and rhythm selection. The Windows delivery passed 185 automated checks; no macOS build existed at that point.

### 1.0.0 — 2026-11-04

首个 Windows 版本：空格／鼠标打拍、BPM 和波动区间、20–300 BPM 经典节拍器、首拍重音、音量及键盘快捷键。

Initial Windows version: keyboard and mouse tapping, BPM and variation range, a 20–300 BPM metronome, accents, volume and keyboard shortcuts.

## 5. 历史版本下载 / Previous release downloads

[所有公开版本 / All public releases](https://github.com/Ziqing-Gu/QingTapTempo/releases)

1.0.6 为首个公开版本；此前的版本记录说明开发历史，旧音色及旧程序未纳入公开仓库。
Version 1.0.6 is the first public release. Earlier entries document development history; previous sound banks and binaries are not included.
