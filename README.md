# Whale Chan · 大肥鱼

给 Windows 版 DeepSeek Harness 的蓝毛小女仆。吃白饭就是吃 Toekn。右键能闹鱼灾、点播 14 组动作，还能让鲸鱼尾巴把地板拍裂。

[下载 Windows 版](https://github.com/sharrrr/Whale-Chan/releases/latest) · [素材与署名](CREDITS.md) · [GPT Chan](https://github.com/sharrrr/GPT-Chan)

## 项目缘起与致谢

我们太喜欢 [KCFindstr 的 Hagemi Pet](https://github.com/KCFindstr/hagemi-pet-agy) 了，也想在 DeepSeek Harness 里有一只这样的桌宠，于是做了 Whale Chan。

摸头时的回弹、贴边倚靠、看上下文吐槽、悬停信息卡和设置界面，都大量参考了 Hagemi Pet 的设计。感谢原作者开源分享！如果你也用 Antigravity，推荐去试试原作。

我们给大肥鱼加了 API 余额和峰谷时段提醒，还让她学会了用尾巴把地板拍裂。可这条鱼最关心的还是省钱。摸摸头，她会先问「这个不要钱吧？」再摸几下，她就自己算明白了。

> 「摸头不消耗 Toekn。」<br>
> 「性价比很高。」

这是一个非官方、非营利的社区项目，欢迎免费使用。立绘和动作的作者、来源及许可见[素材与署名](CREDITS.md)。

<p align="center"><img width="172" alt="待机" src="runtime/assets/idle.png"> <img width="172" alt="敞开吃" src="runtime/assets/feast.png"> <img width="172" alt="鼓脸" src="runtime/assets/puffed.png"> <img width="172" alt="摸头" src="runtime/assets/pat.png"></p>

## 安装

适用于 Windows 10 / 11 x64 和 DeepSeek Harness 桌面客户端。准备 [.NET 8 桌面运行时 x64](https://dotnet.microsoft.com/download/dotnet/8.0) 和 [Node.js 24 或更高版本](https://nodejs.org/)。发布包内有从本仓库源码生成的未签名程序，不需要安装编译器。无需装 GPT Chan。

1. 在 DSH 侧栏打开插件 → 添加插件 → 安装第三方插件。填写本仓库的 Git 地址或下方固定版本地址，检查来源后安装。
2. 启用 Whale Chan 组合包和 `whale-chan` 组件。组件随包默认停用，若页面提示重启请按提示操作。
3. 如果宿主只支持本地导入，可从 Releases 下载 `dsh-whale-chan-0.1.1.tgz`，解压后选择包含 `package.json` 的 `package` 目录。也可将 Windows zip 完整解压后选择根目录。
4. 只想先试用，可下载 `Whale-Chan-v0.1.1-windows-x64.zip`，完整解压，打开 DSH 后双击 `launch.cmd`。不要同时启用两份。

```text
https://github.com/sharrrr/Whale-Chan.git#v0.1.1
```

## 玩法

- 按住她慢慢拖向窗口左边或右边，最多能藏住半个身子。只要有一点越过边缘，松手就会倚在那一侧。往窗口内拖就能离开。
- 快速甩向左右边缘，她会弹回来，晕乎乎地站稳。开启「减少动效」后会直接移到落点。
- 「深度思考」保留了托腮和回神的动作，自动播放和手动点播时都不会出现四个绿色小气泡。
- 戳脸七次，再摸头四次。连续摸头有 12 句循环台词。按住 Ctrl 滚轮可以调整大小。
- 右键选「甩尾拍地」，第 81 帧起 Y 形裂缝随着每次拍击增长。点一下可中断。右键「闹鱼灾」仅在窗口里展示几条爱接话的小鱼，不向任何平台发评论。
- 公开版使用可追溯来源的表情。想换生气和顶盆图，可把自己有权使用的透明 PNG 放进 `%LOCALAPPDATA%\WhaleChan\overrides`，分别命名为 `angry.png` 和 `basin.png`，单图不超过 8 MiB。重启桌宠生效。

## 余额与吐槽

默认不联网，台词、互动和动作无需 API。希望开启余额查询或 AI 吐槽时，由安装者自行配置当前用户的 `DEEPSEEK_API_KEY` 环境变量，重启 DSH 后在右键设置 → AI 中分别打开。无需在插件配置内粘贴密钥，插件不读取 DSH 的凭据文件。请勿将密钥提交到 GitHub 或问题反馈。

- 悬停只显示余额和峰谷状态。余额开关启用后向 [DeepSeek 官方余额接口](https://api-docs.deepseek.com/api/get-user-balance) 发起查询，30 秒内复用结果，旧值有注明。
- 北京时间周一至周五 09:00–12:00、14:00–18:00 标红，其余时间和周末标绿。这是固定时段提醒，不含调休与节假日例外，不是实时账单或价格承诺。
- AI 吐槽通过 DeepSeek 官方接口调用 Flash，消耗安装者的 API 余额。默认只发事件。选「再加上简短摘录」会发送经过基本过滤的发言，过滤无法保证消除敏感信息。保密工作请关闭。
- 窗口只读识别 DSH 当前会话编号。只监听当前前台会话连接后新增的事件，不补读聊天记录作为吐槽。偏好、计数和简单状态记录位于 `%LOCALAPPDATA%\WhaleChan`。没有长期聊天记忆。

## 版本变化与卸载

以 DSH 0.3.0-rc.5 Windows 桌面版为参照。插件按运行中的可执行文件和桌面目录识别宿主，可随安装位置变更。支持普通和 zstd 压缩的 v4 事件流。会话 ID 缺失、重名文件、未知格式时停止会话读取，保留本地互动。未知宿主或无法确认窗口时不显示。未来大版本仍可能需要适配。右键设置 → 关于查看识别状态。

退出桌宠，在 DSH 插件管理器停用或卸载即可。若使用独立启动版，右键退出后移除解压目录即可。个人设置不会随卸载删除。

## 从源码构建

在装有 .NET 8 SDK、Node.js 24+ 的 Windows x64 上运行 `./build.ps1`。用 `npm pack --offline --ignore-scripts` 生成组件包。诊断可运行 `./runtime/WhaleChan.exe --doctor | Out-String` 和 `--inspect`。源码见 `app/` 和 `runtime/host/`。本项目为非官方社区作品。许可见 [LICENSE](LICENSE)、[CREDITS.md](CREDITS.md)。
