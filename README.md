<p align="center">
  <img src="透明素材/Q版-站立.png" alt="梵·醺儿 Q 版" height="155">
  <img src="透明素材/像素96-站立.png" alt="梵·醺儿像素版" height="150">
</p>

<h1 align="center">梵·醺儿桌宠</h1>

<p align="center">
  把最后一杯蜜桃酒递给她，再看看另一只的表情。<br>
  Windows 11 x64 · 双角色 · 中文离线聊天 · 160 条日语语音
</p>

<p align="center">
  <a href="https://github.com/robertwu221/Xuner-Pet/releases/download/v7.1.0/Xuner-Pet-v7.1.0-Standard-win-x64.zip"><strong>下载标准版 · 1.36 GB</strong></a>　·　
  <a href="https://github.com/robertwu221/Xuner-Pet/releases/download/v7.1.0/Xuner-Pet-v7.1.0-Lite-win-x64.zip"><strong>下载轻量版 · 84 MB</strong></a>　·　
  <a href="https://github.com/robertwu221/Xuner-Pet/releases/tag/v7.1.0">发行说明与校验值</a>
</p>

这是《酒鬼女神的酒诡》的**非官方同人作品**。两只醺儿可以同时住在桌面上，分别记住自己的衣服、亲密度和小情绪。点一下会有反应，摸摸头会撒娇，连续偏心其中一只，另一只也会发现。

**V7.1 新增**　[直接选择本机 GGUF，或接入已有的模型服务](#用已有的模型)。感谢 [@pph6a](https://github.com/pph6a) 在 [#1](https://github.com/robertwu221/Xuner-Pet/issues/1) 分享需求、9B 验证代码和测试结果。

## 第一次见面

1. 想直接聊天就下载 **Standard**，已有模型或只想先玩桌宠就选 **Lite**。解压整个 ZIP 到有写入权限的目录，双击 **梵醺儿桌宠V7.exe**。程序免安装，未做数字签名。
2. 右键任意一只打开「小酒馆」，先点头像选人，再试试递水、哄一哄、一起碰杯。
3. 在「月光衣橱」给两只换上不同搭配。选择「坐上窗口」后点一下目标窗口，或者让她们一起追着光标跑到副屏。
4. 右键进入「关机后的第十三秒」。不同的养成进度会改变开场，两次选择通往五种结局。剧情中的关机是虚构情节。
5. 找不到她们时双击任务栏通知区域的头像。要完全退出，用右键菜单的「退出桌宠」。

<p align="center">
  <img src="docs/panel-q.png" width="31%" alt="两只醺儿的独立养成面板">
  <img src="docs/wardrobe.png" width="31%" alt="月光衣橱和三套服装">
  <img src="docs/door.png" width="31%" alt="分支剧情中的一次选择">
</p>

## 用已有的模型

标准版和轻量版都有这两个入口。右键任意一只醺儿，选择「模型设置」。

| 手头有什么 | 怎么选 |
| --- | --- |
| 已经下载的 GGUF 文件 | **本机 GGUF → 浏览**，选好原文件，确认上下文长度，点「保存并启用」。不会复制文件。 |
| 已经启动的 llama.cpp、Ollama 或其他兼容服务 | **兼容接口**，填服务地址、服务实际提供的模型名和可选 API Key。核对发送授权，先点「测试连接」，再保存。 |
| 还没有模型 | 选 Standard 即可离线试聊，也可以用 Lite 从下面三档中选择。 |

<p align="center">
  <img src="docs/settings.png" width="40%" alt="模型设置中的本机 GGUF 和兼容接口按钮">
  <img src="docs/service-editor.png" width="55%" alt="兼容接口的服务地址、模型名、可选密钥和测试连接按钮">
</p>

**本机 GGUF** 会原地读取你选择的文件。请只用可信来源的文本对话模型。程序检查文件头，实际能否使用取决于随附的 llama.cpp 能否加载该架构和对话模板，以及内存是否足够。上下文默认 3072，可设为 1024 至 131072。加载失败可先调小上下文，切换 CPU，或改用兼容服务。文件移动后重新选择即可。

**兼容接口** 使用非流式 Chat Completions。可以填基础地址或完整路径。示例中的端口和模型名请按自己的服务修改。

- llama.cpp 示例 `http://127.0.0.1:8080/v1/chat/completions`，模型名可填启动时指定的别名。参见 [llama.cpp server](https://github.com/ggml-org/llama.cpp/blob/master/tools/server/README.md)。
- Ollama 示例 `http://127.0.0.1:11434/v1`，模型名填写实际安装的名称和标签。参见 [Ollama 兼容接口](https://docs.ollama.com/api/openai-compatibility)。
- 本机回环地址可用 HTTP。其他地址须用 HTTPS，请填写最终地址。程序不会跟随接口跳转。服务端自行管理显卡、线程和模型卸载，桌宠不会启动第二个推理进程或关闭已有服务。
- **发送范围**　测试只发一句固定问候。启用后，模型请求会发送角色设定、相关养成状态、你的问题和该角色在此接口的最近四轮对话。既有本机对话与草稿独立保存于本次夜话，切回本机时恢复。退出或重新保存接口会清空桌宠内的接口对话。外部服务可能记录请求并收费。
- 接口地址、模型名和密钥一起使用 [Windows DPAPI](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.protecteddata.protect?view=netframework-4.8.1) 按当前用户加密存储。更换服务地址需重填密钥。请勿分享运行偏好文件。可在对应窗口点「清除配置」。

## 下载或导入预设模型

**Standard** 附带 Qwen3.5-2B，解压后断网也能聊。**Lite** 保留全部互动、衣橱、语音和剧情。需要自由聊天时，右键选「模型设置」，点一张卡片，选择「下载并启用」或「导入 GGUF」。两版使用同一个程序，装好模型后无需换包。

| 模型 | 权重大小 | 适合 |
| --- | ---: | --- |
| Qwen2.5-1.5B Instruct | 1.12 GB | 更小的内存开销 |
| Qwen3.5-2B | 1.28 GB | 初次使用，标准版内置 |
| Qwen3.5-4B | 2.74 GB | 愿意多留一些内存给对话 |

这三张预设卡片只支持[清单](licenses/组件来源.md)中指定的 Q4_K_M 文件。下载时会连接 Hugging Face。也可以在另一台设备下载，再把文件放到桌宠目录之外，选择对应卡片导入。程序会先核对文件大小和 SHA-256。下载中断需要重试。发现同名损坏文件时，请先退出程序并将该文件移出「本地对话」目录。

<p align="center">
  <img src="docs/pixel-chat.png" width="37%" alt="像素版醺儿的本地试聊">
  <img src="docs/service.png" width="37%" alt="兼容接口模式下的服务状态与切回本机按钮">
</p>

- **本机推理**　默认 CPU，最多 6 线程。支持 Vulkan 显卡加速。游戏模式会把推理限制到 2 个 CPU 线程，降低进程优先级。两只共用一个推理进程，闲置两分钟后释放。
- **对话记忆**　各自保留最近四轮。关闭夜话窗口就结束本次聊天。养成、图鉴、剧情和衣橱另外存档。模型偶尔会答错，尤其是回忆之前的内容时。
- **声音**　每只各 80 条预先合成的日语短句，可以试听、重播或关闭。聊天气泡显示中文，语音按情绪选取，未提供逐字朗读。
- **本机模式**　无需账号、API Key、Python 或 Ollama。随附的推理进程只监听本机回环地址。桌宠不会读屏或根据回答操作桌面。坐窗功能只用到窗口的位置和状态。
- **升级**　先退出旧版，解压到新目录，再将自己的「梵醺儿V7-互动记录.txt」和「梵醺儿V7-运行偏好.ini」复制到新程序旁。旧版导入办法见[使用说明](使用说明.txt)。提问题时请勿上传自己的存档和运行偏好。需要旧版可下载 [V7.0.0](https://github.com/robertwu221/Xuner-Pet/releases/tag/v7.0.0)。

## 从源码运行

需要 Windows x64、.NET Framework 4.8 和 PowerShell 7。在仓库根目录运行以下 **PowerShell 7** 命令，即可构建桌宠并使用隔离存档自检。

~~~powershell
& '.\制作文件\代码\build.ps1' -Check
~~~

生成的 EXE 位于仓库根目录。可直接连接已有兼容服务。要在桌宠中直接加载本机模型，关闭桌宠后在 **PowerShell 7** 中运行以下命令，校验并安装固定版本的 CPU 和 Vulkan 组件。然后启动桌宠，从「模型设置」选择模型。

~~~powershell
& '.\scripts\install-runtime.ps1'
~~~

如果手边已有完整的本项目 Lite 或 Standard ZIP，可以用以下 **PowerShell 7** 命令离线提取推理组件。脚本只取运行文件，模型仍需单独导入。

~~~powershell
& '.\scripts\install-runtime.ps1' -Package '.\Xuner-Pet-v7.1.0-Lite-win-x64.zip'
~~~

[开发与打包](docs/build.md) · [模型来源](licenses/组件来源.md) · [使用说明](使用说明.txt) · [许可范围](NOTICE.md)

## 许可

原创程序代码采用 [MIT](LICENSE)。角色、美术、图标、语音、剧情和第三方依赖另计，详情见 [NOTICE](NOTICE.md) 和[原作二次创作指南](https://alliance-arts.co.jp/zh-CN/news-detail/2795/)。

*Xuner Pet is an unofficial Drunken Goddess Reflux fan project for Windows. Two companions, a branching story and optional offline chat. Use your own GGUF or an existing OpenAI-compatible Chat Completions server. The UI and text are in Chinese, with Japanese voice clips. The MIT license applies to original code only.*
