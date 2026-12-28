# 从源码运行梵·醺儿

Windows 11 x64，.NET Framework 4.8、PowerShell 7。构建和自检无需管理员权限。打包脚本使用 Python 3.11 或更新版本的标准库。

## 目录

| 路径 | 内容 |
| --- | --- |
| [制作文件/代码](../制作文件/代码/) | C#、WinForms、GDI+，构建入口是 build.ps1 |
| [透明素材](../透明素材/) | Q 版、像素版各 58 个姿势，按 Flight.cs 的名称匹配 |
| [日语语音](../日语语音/) | 两组各 80 条 WAV，顺序见[对白索引](../制作文件/日语对白.json) |
| [scripts](../scripts/) | 组件清单、安装、传输测试及打包脚本 |
| 本地对话 | 本地运行时与模型。此目录不会提交到 Git |
| build | 编译响应文件、模拟数据、测试截图和下载缓存 |

## 构建及验证

在干净克隆的仓库根目录使用 PowerShell 7。构建脚本调用系统的 64 位 .NET Framework C# 编译器。请先退出同一目录下的程序。

~~~powershell
& '.\制作文件\代码\build.ps1' -Check
& '.\scripts\test-transfer.ps1'
~~~

第一条命令生成根目录中的 EXE，并在隔离目录使用合成手账检查双角色、剧情、图鉴、衣橱、存档迁移、窗口跟随坐标与语音。自检不会读取正式手账。第二条检查安装时对中断、摘要错误、长度错误和同名文件的处理，不下载模型。

## 启用本地聊天

在仓库根目录使用 PowerShell 7。安装脚本从 llama.cpp 官方发行页下载固定的 Windows x64 CPU 和 Vulkan ZIP，先核对包摘要，再逐个验证所需文件。已有本项目发行包可改用 README 中的离线命令。

~~~powershell
& '.\scripts\install-runtime.ps1'
& '.\梵醺儿桌宠V7.exe'
~~~

在「模型设置」中安装 2B 并退出，再用 PowerShell 7 运行 CPU 测试。有可用的 Vulkan 显卡时可以加上 -TestGPU。

~~~powershell
& '.\制作文件\代码\build.ps1' -Check
~~~

只安装一个模型时会试聊、切换角色、释放推理进程并检查游戏模式。装齐三个模型后还会逐档试聊、检查切换前后存档和对话的一致性。模型输出存在随机性，自检关注进程、界面与存储行为。实际的显卡表现因驱动和硬件而异。

## 验证 V7.1 自选模型和兼容接口

常规自检会检查旧偏好兼容、GGUF 路径和上下文、密钥保护、对话隔离及按钮区域。需要覆盖真实请求时，在仓库根目录使用 PowerShell 7，执行以下命令。

~~~powershell
python '.\scripts\test-connections.py'
~~~

脚本仅使用回环测试服务，验证有密钥和无密钥请求、角色历史分离、固定问候、401、跳转、异常响应和空回复。不会读取用户的正式接口配置。

要试跑真实模型，请先安装本地运行时，再将下方路径换成已有的兼容 GGUF。第一条走桌宠自带的推理进程，第二条由脚本独立拉起本机 llama.cpp 来模拟已有服务，并在桌宠退出后确认它仍响应。脚本最终只停止自己启动的实例。

~~~powershell
python '.\scripts\test-connections.py' --gguf 'D:\Models\model.gguf'
python '.\scripts\test-connections.py' --gguf 'D:\Models\model.gguf' --real
~~~

## 生成发行包

安装标准 2B 权重并完成构建，确保 dist 下没有同名存档，再在仓库根目录使用 PowerShell 7。

~~~powershell
python '.\scripts\package.py'
Get-ChildItem -LiteralPath '.\dist' -Filter '*.zip' | Get-FileHash -Algorithm SHA256
~~~

脚本按清单打包，不会收录个人手账、偏好、聊天内容或其他模型。打包后逐项读回并检查，生成 Lite、Standard 和 SHA256SUMS.txt。两个 ZIP 都要解压到新的可写目录独立测试。仅通过原仓库中的测试不足以证明发行包组件齐全。

## 排查问题

- 第一次加载需要从硬盘读取模型。若启动失败，请检查剩余内存，先试 CPU 和较小的模型。
- 打开窗口后找不到角色时，双击通知区域的托盘图标。游戏模式会降低刷新率，并暂时使用 CPU。
- 下载中断可重新发起或选择本地导入。预设导入仅接受对应清单的 GGUF。自选文件请用「本机 GGUF」。
- 报告故障时可附系统版本、模型档位和错误提示。不要提交自己的聊天、密钥、偏好文件、手账或本地目录截图。
