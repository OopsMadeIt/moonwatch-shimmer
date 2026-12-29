# 来源与再分发说明

月泊星河 · 微闪 17.9 / Moonwatch Shimmer

本版基于 Moonwatch 原工程及 17.9 独立播放器。2026-12-29 更新了构建检查和安装包生成方式，加入配乐选段及按对白调节伴奏的混音脚本。保留原工程 [GNU GPL v3](LICENSE) 的完整文本。项目代码按 GNU GPL 第 3 版提供，不附任何担保。分发可执行文件时请一并提供相应版本的完整源码及构建说明。随包的源码 ZIP 内含构建脚本、渲染源码、播放器和安装器源码。

| 部分 | 来源及说明 |
| --- | --- |
| ANGLE 2.1.26821 (4c0ae3917d4f) | [ANGLE 项目](https://chromium.googlesource.com/angle/angle/) · [随附许可](Assets/ANGLE-LICENSE.txt)。对应 libEGL.dll 与 libGLESv2.dll。 |
| Zstandard 1.5.7 | [Zstandard](https://github.com/facebook/zstd/tree/v1.5.7) · [随附许可](Assets/zstd-LICENSE.txt)。对应 libzstd.dll。 |
| 风声 | 合成风声叠加 Nox_Sound 的 [Foley Clothes Jacket Whoosh](https://freesound.org/people/Nox_Sound/sounds/495390/)，CC0，节选、变速、滤波和混音。 |
| 星屑 | nlux 的 [Small Metal Wind Chime 001](https://freesound.org/people/nlux/sounds/620954/)，[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)，节选、调速、淡化、增益调整及混音。 |
| 配乐 | 《星月轻舞》由作者使用 Suno 生成。随附文件 Audio/music.wav 为 16.2 秒选段，已做均衡和淡入淡出。 |
| 画面与配音 | 两张 1456 × 816 RGBA 底图、图标、四语合成对白和两张播放器帧图随源码提供。未附带语音模型或训练材料。详见 [素材说明](Assets/Credits.txt)。 |
| 字体 | 运行时使用系统字体，未打包字体文件。 |

品牌名称及标志归各自权利人所有。本项目用于非官方的启动界面定制，不代表品牌方的认可。代码许可不授予第三方商标权，第三方素材继续遵循各自条款。
