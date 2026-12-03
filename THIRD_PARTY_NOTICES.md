# 声音来源与第三方说明 / Sound sources and third-party notices

## 本版声音 / Current sounds

- 6 个电子鼓声由本项目振荡器、固定种子噪声、滤波及包络从零合成，不读取第三方录音或预设。脚本为 `tools/synthesize_electronic.py`。
- 11 个原声鼓声来自作者工作室自录的 CHUAN Drum 2.0，通过已保存的 Kontakt 预设录制完整立体声混音，保留原有麦克风及处理设置；仅裁切静音、联动调整声道增益和短尾淡出。
- 本版不含 XO、Drumdrops 或 Slate Digital 的录音。资源来源、音高、力度及 SHA-256 见 `Assets/sources.json`。以上第一方声音随项目 LICENSE 提供。

Six electronic sounds are synthesized from oscillators and seeded noise without third-party recordings or presets. Eleven acoustic sounds are rendered from the author's studio-recorded CHUAN Drum 2.0 through the saved Kontakt preset, preserving its microphone mix and processing. Trimming, linked gain and a short end fade are the only subsequent processing. No XO, Drumdrops or Slate Digital recordings are included. These first-party sounds are supplied under the project LICENSE.

## 开发与系统依赖 / Development and system dependencies

Windows 使用 .NET Framework / WPF；macOS 使用 AppKit、AVFoundation、CoreText 和 Swift 系统运行库。它们继续适用各自平台许可。

音色制作时使用的 Kontakt、ACE Studio，以及可选 Python 依赖 numpy、scipy、soundfile，继续适用各自许可；本仓库未打包这些程序、第三方库或 Kontakt 乐器。运行成品不需要安装它们。

Platform frameworks, optional Python dependencies and the production tools retain their respective licenses. These third-party programs, libraries and Kontakt instruments are not distributed in this repository and are not required to run the finished app.
