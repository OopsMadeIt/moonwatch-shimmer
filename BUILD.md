# Moonwatch Shimmer 17.9

## 在空目录重建

解压源码 ZIP 或使用干净的 Git 工作副本。使用 64 位 Windows 10 或 11、.NET Framework 4.8、Python 3.11 或更高版本、NumPy、pywin32，以及 MinGW-w64 中的 g++、dlltool。需要系统组件 makecab.exe、Windows Installer 和支持 Direct3D 11 的图形环境。重建字幕所用字体包括 Georgia、Segoe UI、Microsoft YaHei UI、Yu Gothic 和 Malgun Gothic。构建完整 MSI 时建议预留至少 6 GB。设备驱动和字体版本可能影响重绘像素。

在包含 build.py 的目录用终端运行以下命令。无需管理员权限。构建不联网、不装入当前系统。

    python -I -B -X utf8 verify.py
    python -I -B -X utf8 build.py

Build/Moonwatch-Shimmer-17.9-Setup.exe 是单文件离线安装包，内嵌 Build/Moonwatch-17.9-Source.zip。Build/Runtime 是未生成缓存的中间目录。请勿单独安装 Build/Install.msi。每次构建生成独立的安装标识。重新运行请解压到新目录。需要重新打包时建议解压到另一干净目录。要修改源码发布自己的版本，请先审阅改动并更新文件清单和相应版本标识。

## 完整安装包与开发修改

先按上文构建 EXE。在同一源码目录中运行下列命令，可生成带预制缓存的完整安装包。这个步骤会调用刚生成的 EXE 离线绘制和校验缓存，随后创建内置 CAB 的 MSI。不会执行实际安装。若本机无法生成定版缓存，此步骤会安全停止。

    python -I -B -X utf8 build.py --full

输出文件为 Build/Moonwatch-Shimmer-17.9-x64.msi。两种安装方式包含相同的源码 ZIP。若已存在本次构建通过验证的 Build/Verified，构建会复核该目录的文件哈希后使用。重新构建请使用全新的工作目录。

校验器仅跳过根目录的 .git 和 Build。为了保持构建输入清晰，新增文件、重解析点、硬链接以及清单外文件会使检查失败。不要把编辑器配置或私人材料放入源码树。Git 使用明细允许列表，避免意外暂存本地文件。审核改动后，以下命令只更新已在清单中的路径，不会添加新文件。

    python -I -B -X utf8 verify.py --refresh
    python -I -B -X utf8 verify.py

添加新的项目文件需要人工审核并同步修改 .gitignore 和 SHA256SUMS.txt。发布前一并核对源码、二进制及版本号。不要用刷新命令绕过下载校验失败。完整性验证仅对可信的校验基准有意义。

## 验证

在 PowerShell 运行下列命令，可以单独验证离线准备阶段。若已构建完整 MSI，此步骤已经执行，无需重复。只有全部缓存通过核验，才会在安装器旁新建 Verified 目录。它不会安装程序或启动宿主。需要至少 1.1 GB 空闲空间、SSSE3、Direct3D 11 和与原版一致的字体与图形栈。

    $result = Start-Process -FilePath ".\Build\Moonwatch-Shimmer-17.9-Setup.exe" -ArgumentList "--prepare-only" -WindowStyle Hidden -Wait -PassThru
    $result.ExitCode

退出码 0 表示成功，5 表示缓存或构建文件未能匹配。7 表示校验目录已存在或系统准备失败。保留旧输出时请换到新的空目录复验。验证后的播放器可以独立试播。


    .\Build\Verified\Moonwatch.exe --preview --muted --lang=en --dark --inspect
    .\Build\Verified\Moonwatch.exe --preview --muted --lang=zh --light
    .\Build\Verified\Moonwatch.exe --settings

参数 --preview 不会启动宿主。语言取 en、zh、ja、ko。请勿把 --launch 或 --replay 用于隔离试播。--inspect 配合静音记录帧计时。该诊断不会记录屏幕或音频。

## 组成

- Player 下的 Once.cs 负责启动、时钟和播放，Preferences.cs 负责选项，LayerOrder.cs 负责切换窗口，Display.cpp 负责画面呈现。Crest.cs 和 Dialogue.cs 负责星光与字幕。Native、Renderer 和 Assets 包含原画、着色器、几何及渲染源码。
- Audio 内的 music.wav 是《星月轻舞》16.2 秒选段，已处理均衡和首尾渐变。它与 wind.wav、stars.wav 均为 48 kHz 双声道 24 位 PCM。四段独立对白为 48 kHz 双声道 16 位 PCM。mix.py 将星屑峰值对齐到第 128 帧，按每种语言的对白位置将伴奏降低 1.9 至 4.3 dB，再合成四条 777600 帧的立体声 16 位 PCM。无需联网、完整歌曲或原始工程。
- Bake.cs 重绘 8 组 972 帧。codec.cpp 以英文帧为基准存储其余语言差量，index.h 是定版各帧的长度与校验索引，Cache.txt 保存对应的十个生成文件的长度和 SHA-256。安装器不采纳不同画面的输出。更换原画或绘制算法后需要自行重新生成并验证基准索引和摘要。
- installer.py 写入使用外部源文件的 Windows Installer 数据表，bundle.py 组装单文件安装程序。Setup.cs 先在独立目录中生成缓存并完整核对，再调用标准 Windows Installer。没有自定义 MSI 脚本。源素材只存一份，运行时需要的原画和第三方库来自内嵌源码 ZIP。源码校验清单覆盖源码 ZIP 内除清单自身外的文件。系统编译器、字体和第三方库的上游源代码不在本包中。所需 ANGLE 与 Zstandard 运行库以二进制形式随附。
- Readme.txt 说明安装、卸载和隐私范围。素材署名与许可见 Assets 文件夹。
