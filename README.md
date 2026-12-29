# 月泊星河 · 微闪｜配乐版

**Moonwatch Shimmer 17.9**　·　Windows x64　·　16.2 秒　·　60 fps

这是适用于 Google Antigravity 的**非官方社区作品**，由作者独立制作，与 Google 无隶属或合作关系。

> 今天，我们一起做点什么呢？

我给每天都要打开的反重力做了一段开场。银丝从裙摆掠过，几颗星屑亮起来。她先说「欢迎回来，主人」，再问我今天想做点什么。赶着开工时，点一下画面就能跳过。

| 深色 · 普通话 | 浅色 · English |
| :---: | :---: |
| [![深色实机画面，银色月牙与随风展开的裙摆](docs/dark.jpg)](docs/dark.jpg) | [![浅色实机画面，淡蓝色月牙与水墨般的裙摆](docs/light.jpg)](docs/light.jpg) |

两张图都取自播放器，点击可看原图。两种主题都支持普通话、美式英语、日语和韩语。画面为 1456 × 816，每次播放 972 帧。这一版把《星月轻舞》的 16.2 秒选段配回了开场。说话时音乐会轻轻收低，风声和星屑音效也保留了。

## 第一次用，下载哪个？

在项目的 **Releases → Assets** 里选一个安装包。一般选第一行就够了。

| 文件 | 大小 | 用途 |
| --- | ---: | --- |
| `Moonwatch-Shimmer-17.9-Setup.exe` | 约 24.5 MiB | **推荐。** 首次安装时在本机生成并核对画面，通常需要几分钟。 |
| `Moonwatch-Shimmer-17.9-x64.msi` | 约 722 MiB | 已带完整画面缓存。小包提示缓存校验失败时选它。 |
| `Moonwatch-17.9-Source.zip` | 约 13.8 MiB | 对应版本的源码、构建脚本和素材，含独立配乐选段。两个安装包内都已附带。 |
| `SHA256SUMS.txt` | 288 字节 | 发布页随附的清单，用来核对上面三个文件。 |

适用于 Windows 10 / 11 x64，需要 .NET Framework 4.8、支持 SSSE3 的处理器和 Direct3D 11。两种安装方式的播放效果相同，安装后约占 779 MiB，建议事先留出 3 GB。

本次更新与下载说明见 [17.9 发布说明](RELEASE.md)。

**安装包未做数字签名。** 请从可信来源下载。在下载目录打开 PowerShell，运行下方命令，将结果与发布页附件 `SHA256SUMS.txt` 中对应的值逐位比对。源码目录内的同名文件只用于检查源码。使用 MSI 时换成对应文件名。来源不明、校验不符或安全软件告警时，请停止安装，保留安全防护。

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath .\Moonwatch-Shimmer-17.9-Setup.exe
```

## 装好以后

1. **先看一遍。** 在开始菜单找到「月泊星河 - 微闪」，打开「设置与试播」。默认是美式英语。选好语言和主题，点「保存并试播」。这里也可以勾选「静音播放」。
2. **和反重力一起启动。** 双击桌面新建的「月泊星河 · 微闪」。如果反重力已在后台运行，会直接唤醒工作区。想按原来的方式启动，继续用原快捷方式即可。
3. **想随时重看。** 在开始菜单选「仅播放动画」，无需启动反重力。单击画面或按 `Esc` 可跳过。

### 为什么双击后只播放动画？

桌面入口只在当前用户的标准安装位置查找 Antigravity。未安装或装在其他位置时，动画依然可以独立播放。安装包不包含 Antigravity，也不会改写它的程序文件。

### 小包为什么会提示缓存校验失败？

显卡、驱动或系统字体不同，可能让本机生成的画面与发布版有差异。小包会停止安装。核对下载文件后，可改用上面的完整 MSI。两种安装方式选一种即可。

### 如何卸载？

关闭动画和设置窗口，在 Windows 设置的「应用」中搜索「月泊星河」并卸载。原有的 Antigravity 及其快捷方式会保留。如果你改过安装目录里的源码，请先另存。

## 隐私与问题反馈

安装和独立播放无需联网或登录。播放器把语言、主题和静音偏好保存在当前 Windows 账户下。跟随系统时会读取 Windows 的明暗设置。联动启动时，播放器会检查目标程序的位置、进程和窗口状态，不读取 Antigravity 的登录凭据、聊天内容或项目文件。Antigravity 本身的联网行为由它自行管理。

普通播放不写性能日志。仅在显式开启静音诊断时，播放器才会把帧计时写入本机临时目录。更多细节见仓库中的 [Readme.txt](Readme.txt) 和 [SECURITY.md](SECURITY.md)。

反馈问题时，请附上 Windows 版本、安装包类型、出现问题的步骤和错误提示。请遮挡截图中的账号、用户名和私人路径，不要公开完整日志或密钥。

## 从源码构建

按仓库里的 [BUILD.md](BUILD.md) 准备环境，在干净的源码目录运行以下命令。构建过程不会执行安装。

```powershell
python -I -B -X utf8 verify.py
python -I -B -X utf8 build.py
```

## 许可与致谢

项目代码沿用 **GNU GPL 第 3 版**。2026 年 12 月 29 日，17.9 配乐版增加了独立音乐选段，并更新了混音脚本、源码清单和说明。欢迎研究、修改和再分发。分发修改版时请保留许可与署名，注明变更及日期，并按许可提供对应源码。完整条款见 [LICENSE](LICENSE)。

感谢 Nox_Sound 提供衣料音效，感谢 nlux 提供风铃音效。配乐《星月轻舞》由作者使用 Suno 生成。运行库许可、音频来源与处理方式见 [NOTICE.md](NOTICE.md) 和 [Assets/Credits.txt](Assets/Credits.txt)。画面、配音、配乐、音效及第三方组件各有权属。Google、Antigravity 及相关标志归各自权利人所有，代码许可不授予第三方商标权。

## English

**Moonwatch Shimmer is an independent, unofficial community project for Google Antigravity. It is not affiliated with, sponsored by, or endorsed by Google.**

This 16.2-second Windows x64 intro supports light and dark themes, with dialogue in Mandarin, American English, Japanese and Korean. This edition features a 16.2-second excerpt from “星月轻舞” alongside wind and chime effects. The music dips gently under each spoken line. Click or press `Esc` to skip.

Under **Releases → Assets**, choose the small EXE first. If local rendering fails verification, use the MSI with prebuilt frames. Both installers are unsigned and include the matching source ZIP. Verify the SHA-256 checksum before installation.

Choose **设置与试播** in the Start menu to change language, theme or sound, or **仅播放动画** to play the intro on its own. The new desktop shortcut opens Antigravity if it is installed in the standard location. Your original shortcut still works.
