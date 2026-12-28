# 梵·醺儿桌宠 / Xuner Pet

这是个人制作的《酒鬼女神的酒诡》（Drunken Goddess Reflux）**非官方二次创作**，免费分享。原作名称、角色及相关知识产权归 Alliance Arts 或相应权利人所有。本项目未获官方认可或背书。

## 许可范围

- 本项目的原创程序代码、构建与测试脚本按 [MIT](LICENSE) 发布。可以修改、复用和商用这部分代码，请保留版权声明和许可全文。
- MIT 许可不涵盖原作角色、美术、图标、语音、剧情、角色台词或展示截图。角色内容既有单独的资源文件，也有源代码中的文本常量。本项目不授予原作权利，也不将这些资源作为通用素材包授权。使用角色相关内容前请查阅 [Alliance Arts 的二次创作指南](https://alliance-arts.co.jp/zh-CN/news-detail/2795/)。
- 角色图和图标为本项目制作的同人图像，制作中使用了图像生成工具。日语短句用 [Kokoro](https://huggingface.co/hexgrad/Kokoro-82M) 和 [misaki](https://github.com/hexgrad/misaki) 合成，角色语音为预先生成的 WAV。程序不依赖语音合成服务。
- 酒馆、饮品和数值均属于虚构互动。请遵守所在地的饮酒年龄规定。

## 随附组件

两种 Windows 下载包都包含 llama.cpp 的 CPU、Vulkan 运行组件及所需的 OpenMP 库。Standard 另含未经修改的 Qwen3.5-2B Q4_K_M 权重。Lite 不含权重。另外两个预设模型仅在用户选择下载或本地导入时安装。自选 GGUF 直接读取用户指定的文件，兼容接口连接用户配置的服务。用户自备的模型和第三方服务分别适用其自身许可和使用条款。

| 组件 | 来源与许可 |
| --- | --- |
| llama.cpp | [ggml-org / b13368](https://github.com/ggml-org/llama.cpp/releases/tag/b13368) · [MIT](licenses/llama.cpp-LICENSE.txt) |
| LLVM OpenMP | [许可与 LLVM 例外](licenses/libomp-LICENSE.txt) |
| Qwen2.5-1.5B Instruct、Qwen3.5-2B、Qwen3.5-4B | [模型来源及校验值](licenses/组件来源.md) · [Apache-2.0](licenses/Qwen-LICENSE.txt) |

THE MIT LICENSE COVERS ORIGINAL SOFTWARE CODE ONLY. This is an unofficial fan work. Character designs, artwork, story, dialogue, voice clips and third-party components are outside the code license. [Fan content guidelines](https://alliance-arts.co.jp/en/news-detail/2794/).
