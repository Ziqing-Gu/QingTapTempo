# 版本记录 / Version history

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
