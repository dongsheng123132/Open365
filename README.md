<h1 align="center">Open365 · 开源电脑助手</h1>

<p align="center">作者 / Author：He Fangsheng (贺方升 / 贺去病; also known as Dosen)· <a href="https://www.hequbing.com">hequbing.com</a></p>

本项目在官网的专页：[Open365](https://www.hequbing.com/projects/open365)

<p align="center"><strong>无广告、无弹窗、无捆绑、不联网上传的开源 Windows 电脑维护工具。</strong></p>

<p align="center">
  <a href="#安装">安装</a> ·
  <a href="#功能v1">功能</a> ·
  <a href="README.en.md">English</a> ·
  <a href="AGENTS.md">AI 自动化说明</a>
</p>

[![License: Apache 2.0](https://img.shields.io/badge/License-Apache_2.0-blue.svg)](LICENSE)

<p align="center">
  <img src="docs/open365-demo.png" alt="Open365 真实运行 — open365 scan 只读扫描出可释放 13.10 GB，逐项明细，先报告再删、绝不静默删" width="600">
</p>

## 为什么做这个

市面上的"安全卫士 / 电脑管家"类软件功能实用，但普遍广告弹窗多、捆绑安装、
后台常驻、行为不透明。Open365 用开源、透明的方式把最常用的几个电脑维护功能
重做一遍 —— 让你**看得见每一步、装得放心、随时能卸**。

**核心理念**：所有操作都基于 Windows 自带能力（`netsh` / `ipconfig` / 注册表 / `Get-*` cmdlet），
没有自研驱动、没有后台服务、没有联网上传。源码就是几个 PowerShell 脚本，记事本就能看。

## 1.5.1 快速入门

[下载 Windows 便携包](https://github.com/dongsheng123132/Open365/releases/latest/download/Open365-Windows.zip) · [版本说明和 SHA256 校验值](https://github.com/dongsheng123132/Open365/releases/latest)

首页优先显示需要处理的问题。点击对应行查看详情。运行进程、软件卸载、软件搬家和守夜模式在左下角「更多工具」中。

解压整个便携包，双击 **Open365.exe**。请保留同目录的 engine、core 和 VERSION。Windows 会请求管理员权限。首次打开只检查本机防护设置和系统概况。

- **想检查电脑**　点「完整体检」，依次查看各项返回的结果。某项未确认时可单独打开重试。体检只读，网络检测会访问测试网站。
- **空间不足**　点「磁盘清理」，看清类型、风险和恢复方式，选择后先看清理预览。「仅查看」的项目不允许勾选。
- **开机慢**　点「开机启动」，按程序名搜索并核对启动命令。禁用后仍可手动打开程序。需要时从「已禁用」恢复。
- **担心病毒**　点「安全防护」，检查 Defender、防火墙和更新服务。快速扫描由 Microsoft Defender 执行，扫描结果请查看 Windows 安全中心。Open365 本身不提供独立杀毒引擎或实时拦截。

关闭主窗口后仍可从托盘重新打开。要完全退出，请右键托盘图标选择「退出 Open365」。

## 功能（v1）

| 功能 | 说明 | 对应能力 |
|------|------|------------|
| 🔧 **网络修复** | 对照直连与代理结果，确认后再修改设置 | 断网修复、LSP修复、DNS优选 |
| 🧹 **磁盘清理** | 先认清每块空间**属于谁、为什么存在、何时到期、怎么恢复**，再按治理计划决定处理：可重建的缓存、已过期的临时文件可直接处理；回收站等不可恢复项必须你确认。先观察、再计划、留收据 | 空间治理、C盘清理 |
| 🚀 **开机启动管理** | 搜索和筛选启动项，查看完整命令，新增自启，**禁用可一键还原** | 启动项管理 |
| 🧠 **进程管理** | 列出运行进程并一键结束占用资源的进程，**关键系统进程自动保护、禁止结束** | 任务管理、进程查看 |
| 🗑️ **强力卸载** | 列出/搜索/卸载软件 + **残留一键清理**（顽固/捆绑软件也能卸；残留目录移备份区、注册表导出后删，可还原） | 软件管家、强力卸载 |
| 🛡️ **安全护盾** | 自检并一键开启 **Windows 自带**的实时杀毒(Defender)/防火墙/系统更新 | 系统防护检查、调用 Defender 扫描 |
| 🌙 **守夜模式** | 让 AI 通宵干活时电脑**不熄屏/不睡眠/不锁屏/不被更新重启**，退出自动还原（面向 AI 时代） | —（AI 时代新需求） |
| 📦 **软件搬家** | 微信/QQ/钉钉/企业微信数据目录**整体搬到别的盘**（C 盘瘦身），原位置留目录联接、软件无感读写，**可一键还原** | 数据搬家、C盘瘦身 |
| 🔔 **检查更新** | 你点了才查有没有新版；**只发一个空 GET、不带机器码、不自动下载、不静默替换文件** | 软件升级 |

### 如何看待检查结果

安全页反映 Windows 报告的状态。其他杀毒软件或单位策略可能影响 Defender。无法读取时请先核对当前提供程序，避免盲目复位。更新服务可用也不等于所有补丁都已安装。

网络诊断只反映本次测试。直连成功、代理失败时先检查代理软件。单个测试网站不可达时，不自动推断 Windows 网络栈已损坏。修改代理或 DNS 前请记下原设置。

## 安装

### 一键安装（推荐）

克隆仓库后，在仓库目录里跑一条命令即可（用 Windows 自带 csc 编译，无需装任何 SDK）：

```powershell
powershell -ExecutionPolicy Bypass -File install.ps1
```

- 想开机自启：加 `-Autostart`
- 只编译不启动：加 `-NoLaunch`
- 卸载：`powershell -ExecutionPolicy Bypass -File install.ps1 -Uninstall`（只删快捷方式/自启，不碰源码和你的数据）

安装脚本会：编译 `Open365.exe` → 在桌面建「Open365」快捷方式 → 启动托盘。全程离线、幂等、可重复跑。

### 让 AI 帮你装

如果你在用 AI 助手（Claude Code / Cursor 等）装机，直接把仓库地址给它，它会读根目录的 **[AGENTS.md](AGENTS.md)** ——里面有面向 AI 的结构化安装/验证/调用说明（带退出码判断），可无人值守装好。

## 用法

### 给朋友：双击即用

把整个 `Open365` 文件夹发给朋友，让他双击 **`open365.bat`**（会自动请求管理员权限），
进中文菜单，按数字选功能。零安装、零依赖。

### 图形界面：管理中心

双击 **`Open365.exe`** 直接打开「电脑体检」首页，同时保留右下角托盘图标。
左键点击托盘回到首页，右键打开全部功能菜单。使用 `Open365.exe --tray`
可只常驻托盘；新安装的登录自启任务使用这个参数。已有自启任务需重新运行
`install.ps1 -Autostart` 才会更新参数。**九大功能全部图形化**：

- **💻 电脑体检**　安全防护、磁盘清理、开机启动、网络诊断分别显示结果。可以直接进入任意一项，无需等待全部完成。
- **🚀 开机启动**：搜索名称、路径或来源，按启用/禁用/可按需关闭筛选；选中程序查看完整命令与本地建议，再禁用或恢复。点「新增自启」选择程序、填写名称和可选参数，下次登录生效。操作在后台执行，同名项冲突会拒绝覆盖。
- **🧠 运行进程**：按内存排序，每项 `[结束]`；**关键系统进程置灰、禁止结束**，不会把电脑搞死机。
- **🧹 磁盘清理**：先观察每块空间属于谁、为什么存在、何时到期、怎么恢复（能重建的缓存 / 已过期的临时文件 / 不可恢复项三类分清），再按治理计划逐项决定；**回收站等不可恢复项默认不选**，执行前后都有观察记录、收据可查。
- **🔧 网络修复**：五项连通性逐项亮灯 + 病因结论，按病因给**最小修复**按钮，另有清代理/换DNS快捷键。
- **🛡️ 安全护盾**：三道防线逐行状态 + 单项开启 / 一键复位 / 快速查杀 / 更新病毒库。
- **🗑️ 软件卸载**：搜索 + 列表 + 行内 `[卸载]` `[查残留]`；残留弹窗里可**一键清理（可还原）**——
  目录移到备份区、注册表导出后删，备份区带「还原说明」，随时搬回。
- **🌙 守夜模式**：图形开关，可设时长/是否允许熄屏，退出自动还原（进程内实现，关掉即还原）。
- **📦 软件搬家**：列出微信/QQ/钉钉/企业微信数据目录（位置/大小/状态），填目标盘一键搬家；每次搬家写记录，随时还原。

左下角版本号 / 托盘「关于 Open365」里有 **🔔 检查更新**——
点了才查，查完只告诉你有没有新版和去哪下，**不后台下载、不静默替换文件**（见下方「联网说明」）。

GUI 只是个"按钮面板"：它读引擎的 `-Json` 输出来渲染、点按钮就调对应引擎，所有真正的动作都在
`engine/*.ps1` 里、看得见。改 GUI 后用 `tools\build-gui.ps1` 重新编译（用 Windows 自带 csc，无需装任何 SDK）。

### 命令行（高级）

```powershell
# 网络
open365 network diagnose          # 网络体检（只读，自动判断病因）
open365 network repair-all        # 一键全修复
open365 network clear-proxy       # 清除被流氓软件设的代理

# 空间治理（C 盘空间：先认清归属、生命周期与恢复方式，再决定动谁）
open365 scan                      # 观察可治理空间（只报告，旧入口，兼容保留）
open365 clean                     # 旧清理入口（逐项确认，兼容保留）
open365 cleaner scan              # 观察所有白名单空间对象（只读：observation 事实 + policy 治理策略两层）
open365 cleaner plan -Keys user-temp,chrome-cache -Json      # 把选中的对象编译成治理计划（只读：plan_id/预计释放量/风险分组/是否含不可恢复项）
open365 cleaner apply -Keys user-temp,chrome-cache -PlanId plan:xxx -RequestId <id> -Json   # 执行治理计划（plan_id 校验 + request_id 幂等 + 显式确认）
open365 cleaner history -Limit 20 -Json                       # 查看最近的治理收据（只读）

# 或统一走动作核心（GUI/CLI/AI 同源入口，参数以注册表 schema 为准）
open365 action run cleaner.plan -InputJson '{"keys":"user-temp,chrome-cache"}' -Json
open365 action run cleaner.apply -InputJson '{"keys":"user-temp,chrome-cache","plan_id":"plan:...","request_id":"<稳定ID>"}' -Confirm -Json
open365 action run cleaner.history -Json

# 启动项
open365 startup list              # 列出开机启动项
open365 startup disable -Id <id>  # 禁用（可还原）
open365 startup enable  -Id <id>  # 恢复

# 进程
open365 process list              # 列出运行进程（按内存排序，只读）
open365 process kill -Id <PID>    # 结束某个进程（关键系统进程会被拒绝）

# 卸载
open365 uninstall search <关键词>       # 按名字搜软件全家桶
open365 uninstall uninstall <id>       # 卸载
open365 uninstall residue <关键词>      # 扫残留（只报告）
open365 uninstall residue-clean <关键词> # 清残留：目录移备份区+注册表导出后删（可还原）

# 安全护盾（换/卸杀软前必跑）
open365 security check             # 自检：Defender/防火墙/更新 是否都开着（只读）
open365 security enable-all        # 一键复位：开启实时防护+防火墙+Update 服务
open365 security scan              # 用 Defender 跑一次快速扫描

# 守夜模式（让 AI 通宵干活，电脑不熄屏/不睡眠/不被更新重启）
open365 focus on                  # 进入守夜模式，按任意键退出（自动还原）
open365 focus on -Hours 8         # 守 8 小时后自动退出
open365 focus on -AllowScreenOff  # 只防睡眠，允许屏幕熄灭省电
open365 focus on -AllowUpdateReboot  # 不挡更新重启（默认会临时挡，需管理员）
open365 focus status              # 看当前熄屏/睡眠超时（只读）

# 软件搬家（微信/QQ/钉钉/企业微信数据目录迁盘，可一键还原）
open365 relocate list             # 列出可搬家的数据目录（位置/大小/状态，只读）
open365 relocate status           # 看搬家记录（哪些搬过、状态如何，只读）
open365 relocate move -App qq -Target "D:\Open365搬家"   # 搬家（会交互确认，加 -Yes 跳过）
open365 relocate restore -App qq  # 还原回 C 盘原位置（会交互确认，加 -Yes 跳过）

# 检查更新（唯一会出网的命令，只查不装）
open365 update                    # 查有没有新版
open365 update sources            # 看它会去问哪个地址
open365 update check -Url https://你的镜像/version.json   # 自建/内网源（指定后不再回落 github）
```

所有引擎都支持 `-Json` 输出结构化结果，方便接 GUI / 自动化。

## 安全设计

- **只读优先**：诊断、扫描、列表都不改任何东西，先看清楚再动手。
- **可还原**：启动项禁用是"移到备份键/目录"，不是删除，随时一键恢复。
- **不可逆操作要确认**：卸载软件、删文件前都需确认（或显式 `-Yes`/`-Force`）。
- **白名单**：空间治理只碰白名单内的可重建缓存 / 已过期临时文件，不碰文档/桌面/下载；进程管理对关键系统进程一律拒绝结束。
- **透明**：核心是纯 PowerShell + bat；图形外壳是 C# WinForms（源码在 `gui/`，用系统自带 csc 编译，无第三方依赖）。

### 联网说明

完整体检和网络诊断会检测网关、DNS、外部连接及测试网页。Defender 更新和扫描使用 Windows 自身的网络策略。以下说明适用于「检查更新」和 `open365 update`。

| | 做什么 | 不做什么 |
|---|---|---|
| 请求 | 向 GitHub 发一个 **空请求体的 GET**，问最新 Release 的版本号 | 不发机器码 / 硬件信息 / 使用统计 / 任何本机数据 |
| 结果 | 告诉你有没有新版、去哪下 | **不后台下载、不静默替换文件、不装任何东西** |
| 时机 | 只在你点了/敲了之后 | **没有开机自动检查，没有后台定时联网** |

实现全在 `engine/update.ps1`（一百多行明文 PowerShell，记事本就能看完）。
不想让它碰 github：`-Url` 或环境变量 `OPEN365_UPDATE_URL` 指到你自己的地址，
指定之后**只查你给的那个源**，不会再偷偷回落到 github。

## 一个动作，三个入口（影核协议）

Open365 的按钮、命令行和 AI 调用指向**同一个动作实现**，不是三份各写各的代码。
这套规范是 [ActionParity / 影核协议](https://github.com/dongsheng123132/action-parity)。

```powershell
powershell -File core\action-core.ps1 list -Json                     # 有哪些动作
powershell -File core\action-core.ps1 describe security.check -Json  # 契约自描述
powershell -File core\action-core.ps1 run security.check -Json       # 执行
powershell -File core\action-core.ps1 verify                         # 无头自测全套
```

给 Codex / Claude Code / Hermes 开发本项目时，根目录还提供了可发现的
`action-parity.config.json` 和可执行证据计划 `action-parity.verify.json`；AI 不用先通读规范，
运行 `action-parity context . --json` 就能知道注册表、生成物和完成检查在哪里。

好处很直接：改系统的动作默认拒绝执行（必须显式 `-Confirm`）；引擎输出一旦漂移会
当场报错，而不是让界面读到 `null`；AI 不用截图点鼠标就能把业务逻辑整轮测一遍。
详见 [docs/影核协议改造.md](docs/影核协议改造.md)。

## 测试

```powershell
powershell -ExecutionPolicy Bypass -File tests\run-all.ps1
```

自测会**模拟真实故障再验证修复**（如注入假代理、在沙盒造垃圾文件、起一个一次性进程再结束、
造假残留再清理并验证可还原、造假搬家记录再验证搬家/还原），全程不碰你的真实数据，结束自动还原。
当前回归入口包含 15 组测试。建议只在隔离的 Windows 测试机上运行，网络测试会短暂更改当前用户代理。

## 路线图

- [x] 网络修复引擎（已自测）
- [x] 空间治理引擎（已自测）
- [x] 启动项管理引擎（已自测）
- [x] 进程管理引擎（list/kill，关键系统进程保护，已自测）
- [x] 强力卸载引擎
- [x] 安全护盾引擎（Defender/防火墙/更新 自检+一键复位，已实测）
- [x] 守夜模式引擎（AI 通宵干活防熄屏/防睡眠，退出自动还原，已实测）
- [x] 图形界面：托盘常驻 + 「管理中心」（开机启动 / 进程 一键开关，C# WinForms，系统 csc 编译、零依赖）
- [x] 网络 / 清理 / 安全 / 卸载 / 守夜 全部图形化（勾选清理、连通性亮灯、防线状态行、搜索卸载、守夜开关）
- [x] 电脑体检：逐项反馈、无法确认提示、直达处理入口
- [x] 残留一键清理（目录移到备份区 + 注册表导出后删，可还原；危险/过短关键词安全拦截；已自测）
- [x] 软件搬家引擎（微信/QQ/钉钉/企业微信数据目录迁盘；junction+robocopy、先复制成功才删源、可一键还原；47 项离线自测全过）
- [x] 软件搬家图形化（管理中心「软件搬家」页：目标盘输入 + 列表 + 行内搬家/还原；托盘菜单直达）
- [ ] 治理规则扩充（更多浏览器 / 常见软件缓存）

## 技术栈

- 核心引擎：PowerShell（Windows 自带，零依赖）
- 图形界面：C# WinForms（用 Windows 自带 .NET / csc 编译，无第三方依赖；源码在 `gui/`，`tools\build-gui.ps1` 一键重编）
- 协议：Apache-2.0（含专利授权保护，对全球/商业场景更稳）

## License

[Apache-2.0](LICENSE) —— 自由使用、修改、商用，含专利授权条款。

> 集成的第三方开源组件各自保留其原始许可证与署名（见 `NOTICE`）。
> Open365 只集成**宽松许可**(MIT/Apache/BSD/MPL/ISC)的组件，不集成 GPL/AGPL 代码。

<!-- xlink:related -->

## 相关项目

- [U-Claw 虾盘](https://github.com/dongsheng123132/u-claw): 便携 U 盘工作空间，让配置、记忆与会话随身带走。公开源码，持续迭代。
- [Redline 文件工作台](https://github.com/dongsheng123132/redline): 预览多种文件、圈选标注，选择 AI 处理，再逐处对照新产物。当前为早期工作台，保留源文件。
- [FastCP](https://github.com/dongsheng123132/fastcp): 为批量 U 盘部署与多目标复制设计，支持并行写入、增量复制和哈希校验，提供跨平台二进制。

