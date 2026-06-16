# ROM-Server.Host

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Harmony](https://img.shields.io/badge/Harmony-2.3.3-blue)](https://github.com/pardeike/Harmony)
[![Version](https://img.shields.io/badge/version-0.6.7-green)](ROM-Server.Host/ROM-Server.Host.csproj)

为 [Romestead](https://store.steampowered.com/app/1805320/Romestead/) 官方专用服（Steam App **4763510**）提供的 **.NET 8 Harmony 补丁宿主**。在不修改原版 `Server.dll` 的前提下，扩展游戏内 `.指令`、控制台命令、YAML 配置、权限、封禁、MOTD 与定时公告等功能。

---

## 平台支持

| 场景 | 支持情况 |
|------|----------|
| **运行（生产部署）** | **仅 Linux x86_64** |
| **原生 Windows 运行** | **不支持** |
| **macOS / ARM Linux 运行** | **未验证，不建议** |
| **Windows 上编译源码** | 支持（需本地 `server/` 放置游戏 DLL 作编译引用） |

**运行仅支持 Linux x86_64 的原因：**

- Steam App `4763510` 官方专用服 depot 为 **Linux**，包含 `linux64/steamclient.so` 等原生库
- 启动需设置 `LD_LIBRARY_PATH`（见 Release 包内 `start.sh`），依赖 Linux 动态链接器
- 宿主虽为 .NET 8 托管程序，但运行时加载原版 `Server.dll` / `CandideServer.dll` 及上述原生组件，**无法在 Windows 上直接 `dotnet ROM-Server.Host.dll` 联机开服**

在 Windows 上开发时，可在 **WSL2（Linux x86_64）** 或 Linux VPS / 翼龙面板容器中部署运行；Windows 本机仅用于编译与调试源码。

---

## 知识产权与第三方资源（必读）

**本仓库仅包含 ROM-Server.Host 自研源码，不包含、不捆绑、不分发任何 Romestead 游戏文件。**

Romestead 及专用服相关程序集、资源版权归 **Beartwigs** 所有。开发者须自行通过 Steam 等**合法渠道**获取游戏文件，并遵守其 EULA 与适用法律法规。

| 要求 | 说明 |
|------|------|
| **自行引入** | 编译与运行前，须在本地 `server/` 目录手动放置官方专用服 DLL（见 [`server/README.md`](server/README.md)） |
| **禁止入库** | 勿将 `*.dll`、`Content/` 等游戏资源提交 Git 或上传 GitHub |
| **禁止再分发** | 勿在 Release、Docker 镜像、网盘等渠道附带游戏二进制 |
| **第三方身份** | 本项目为社区补丁工具，**与 Beartwigs / Romestead 官方无关**，亦未获官方背书 |

违反上述约定可能导致知识产权纠纷；仓库维护者不对开发者擅自分发游戏文件承担责任。

---

## 游戏文件引用说明

本项目**在代码层面依赖**官方专用服程序集，但**仓库内不提供**这些文件。引用分为两类：

### 编译期引用（`ROM-Server.Host.csproj`）

以下程序集通过 `HintPath` 指向本地 `server/` 目录，仅用于编译；均设置 `Private=false`，**不会**复制到构建输出：

| 引用 | 默认路径 |
|------|----------|
| `CandideServer.dll` | `..\..\server\CandideServer.dll` |
| `Shared.dll` | `..\..\server\Shared.dll` |
| `LiteNetLib.dll` | `..\..\server\LiteNetLib.dll` |
| `MonoGame.Framework.dll` | `..\..\server\MonoGame.Framework.dll` |
| `RiptideNetworking.dll` | `..\..\server\RiptideNetworking.dll` |

源码中大量 `using CandideServer.*` 即依赖上述引用，**克隆后无法直接构建**，须先按 [`server/README.md`](server/README.md) 准备本地文件。

### 运行时加载（`Program.cs` 等）

宿主启动时从**专用服根目录**（含 `config.json` 的部署目录）动态加载：

| 文件 | 加载位置 |
|------|----------|
| `CandideServer.dll` | `AssemblyLoadContext.LoadFromAssemblyPath` |
| `Server.dll` | 调用 `Server.Program.Main` 进入原版主循环 |

`ServerRootLocator`、`HostConfig` 通过检测 `Server.dll` 定位根目录。运行环境须为**完整官方专用服目录**，而非仅有上述 5 个编译用 DLL。

---

## 功能特性

| 类别 | 能力 |
|------|------|
| **玩家** | TPA 传送、`.spawn` 出生点、传送冷却、`.whoami`、`.auth` 临时认证 |
| **管理** | `.god`（含穿墙）、`.kill` / `.heal` / `.healall`、`.tp` / `.tphere`、`.give` / `.item`、`.speed` |
| **运维** | 控制台扩展（`say` / `kick` / `ban*` / `rmreload` 等）、封禁（名/IP/Steam）、MOTD、定时公告 |
| **配置** | 6 个 YAML 配置文件，支持热载（`rmreload` 或文件 mtime 自动检测） |
| **日志** | 可选文件日志 `Logs/`、`[CHAT]` 控制台纯文本输出（剥离 RichText 标记） |

游戏内指令以 **`.`** 为前缀（如 `.help`、`.tpa`）；控制台扩展命令无前缀（如 `say`、`ban`）。

---

## 前置条件

- **运行环境**：**Linux x86_64** + [.NET 8 Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)
- **编译环境**（可选）：任意支持 .NET 8 SDK 的系统（含 Windows）
- 已通过官方渠道获取的 Romestead **Linux** 专用服（Steam App `4763510`）
- 专用服默认监听 **UDP 8050**

---

## 仓库结构

```
.
├── ROM-Server.sln              # 解决方案
├── ROM-Server.Host/            # 宿主主项目
│   ├── Program.cs              # 启动入口（运行时加载 Server.dll）
│   ├── ROM-Server.Host.csproj  # 编译期引用 server/*.dll（见上文）
│   ├── Patches/                # Harmony 补丁
│   ├── Commands/               # 游戏内 / 控制台指令
│   ├── Permissions/            # 权限与临时认证
│   ├── Ban/                    # 封禁服务
│   ├── Motd/                   # 进服欢迎语
│   ├── Broadcast/              # 定时公告
│   └── Util/                   # 日志、聊天、解析等工具
├── server/                     # 本地专用服占位（仅 README 入库，DLL 由开发者自备）
│   └── README.md
└── README.md
```

### 准备 `server/` 目录

详细步骤与合规要求见 **[`server/README.md`](server/README.md)**。

简要流程：

1. 通过 SteamCMD 等获取 App `4763510` 专用服
2. 将所需 DLL 放入仓库根目录 `server/`（或修改 `HintPath` 指向你的路径）
3. 确认 `.gitignore` 已忽略 `server/*`（仅 `server/README.md` 可提交）

### 编译路径说明

`ROM-Server.Host.csproj` 中游戏引用默认指向 `..\..\server\`（适用于 monorepo 中 `src/` 子目录结构）。

**若将本目录作为独立 GitHub 仓库发布**，请将全部 `HintPath` 改为 `..\server\`：

```xml
<HintPath>..\server\CandideServer.dll</HintPath>
```

---

## 构建

```bash
# 须先完成 server/ 本地准备，否则编译失败
dotnet build ROM-Server.Host/ROM-Server.Host.csproj -c Release

# 发布（输出到 publish/）
dotnet publish ROM-Server.Host/ROM-Server.Host.csproj -c Release -o ./publish
```

构建产物**仅含**自研宿主与开源依赖：

- `ROM-Server.Host.dll` — 宿主入口
- `0Harmony.dll`、`YamlDotNet.dll` — NuGet 依赖

**不含**任何 Romestead 游戏程序集。

---

## 部署与运行

> **平台**：以下步骤适用于 **Linux x86_64**。不支持在原生 Windows 上运行专用服。

将 `publish/` 中的宿主 DLL **复制到已部署的官方专用服根目录**（与 `Server.dll`、`Content/`、`linux64/` 同级），然后：

```bash
export LD_LIBRARY_PATH="$PWD:$PWD/linux64"
dotnet ROM-Server.Host.dll
```

启动链：

```
ROM-Server.Host.dll
  → HostConfig / Harmony PatchAll
  → 各 Service 初始化
  → Server.Program.Main()   # 原版专用服主循环
```

### 配置文件

在专用服根目录放置 YAML 配置（需自行从示例创建或复制）：

| 文件 | 说明 |
|------|------|
| `ROM-Server.Host.yaml` | 宿主：`serverRoot`、`fileLogEnabled`、`chatSenderName` 等 |
| `ROM-Server.Admin.yaml` | 权限：`defaultRole`、`authKeys`、`admins` |
| `ROM-Server.Player.yaml` | TPA 超时、传送冷却、出生点 |
| `ROM-Server.Ban.yaml` | 封禁列表 |
| `ROM-Server.Motd.yaml` | 进服 MOTD |
| `ROM-Server.Broadcast.yaml` | 定时全服公告 |

热载：游戏内或控制台执行 `rmreload`（Admin+）；部分 Host 字段（如 `fileLogEnabled`）需重启生效。

### 权限模型

角色层级：`player` < `moderator` < `admin` < `superadmin`

- **永久权限**：`ROM-Server.Admin.yaml` → `admins`（SteamID 在 IP/LiteNetLib 环境下暂不可靠）
- **临时权限**：`authKeys` + 游戏内 `.auth <角色> <密钥>`（断线失效）
- 管理指令需 `HasStaff`：达到等级 **且**（Steam 绑定或临时认证）

---

## 指令速查

### 游戏内（`.` 前缀）

| 权限 | 常用指令 |
|------|----------|
| 玩家 | `.help` `.tpa` `.tpahere` `.tpaccept` `.spawn` `.whoami` `.auth` |
| Moderator+ | `.online` `.kick` |
| Admin+ | `.tp` `.tphere` `.god` `.kill` `.heal` `.give` `.item` `.say` `.ban*` `.speed` `.rmreload` |

### 控制台扩展

`say` · `online` / `who` · `kick` · `god` · `kill` · `heal` · `healall` · `tp` · `tphere` · `give` · `speed` · `rmreload` · `ban` · `banall` · `banip` · `unban` · `banlist`

原版控制台命令（`list` / `save` / `stop` 等）保持不变。

完整列表可在运行后于控制台输入 `help` 查看。

---

## 技术架构

| 项 | 值 |
|----|-----|
| 运行时 | .NET 8 |
| 补丁框架 | [Lib.Harmony](https://github.com/pardeike/Harmony) 2.3.3 |
| 配置解析 | [YamlDotNet](https://github.com/aaubry/YamlDotNet) 16.3.0 |
| Harmony ID | `com.romserver.host` |

核心补丁包括：`ChatCommandPatch`（拦截 `.` 指令）、`ConsoleCommandPatch`（控制台扩展）、`LoginSteamIdPatch`（封禁/MOTD）、`GodModePatch`（上帝模式）等。

---

## 已知限制

- **运行平台仅限 Linux x86_64**；无 Windows / macOS 专用服官方包，不可跨平台运行
- 克隆后**不能**直接 `dotnet build`，须先本地引入游戏 DLL
- 游戏大版本更新后，Harmony 补丁可能需要适配
- SteamID 永久权限在 IP 直连环境下不可靠，建议使用 `authKeys` + `.auth`
- `.give` / `.item` 物品 ID 随游戏版本变化

---

## 相关链接

- Romestead 游戏：[Steam](https://store.steampowered.com/app/1805320/Romestead/)
- 官方专用服 Steam App：`4763510`
- 默认端口：`8050/UDP`

---

## 作者

- **Shuazi233** — [GitHub](https://github.com/Shuazijun)
- 联系：1773838406@qq.com

---

## License

本项目**源码**以 MIT 或作者指定许可证发布（请在发布时补充 `LICENSE` 文件）。

**Romestead 游戏程序集与资源不在本许可证范围内**，版权归 Beartwigs 所有。使用本宿主前请确保已合法获取专用服，且不得将游戏文件与本项目一并再分发。
