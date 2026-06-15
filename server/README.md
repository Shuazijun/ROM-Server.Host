# 游戏专用服文件（开发者本地目录）

> **本目录仅保留说明文件，不包含任何 Romestead 游戏资源。**

## 重要声明

`CandideServer.dll`、`Server.dll` 及其依赖版权归 **Beartwigs** 所有。  
开发者须通过 **Steam / SteamCMD 等官方渠道** 自行获取专用服文件，并仅在本地用于编译与运行。

**请勿：**

- 将游戏 DLL、`Content/` 等资源提交到 Git 或发布到 GitHub
- 在 Release 中捆绑、镜像或再分发游戏二进制
- 在未获授权的情况下向他人提供游戏文件

本开源仓库仅分发 **ROM-Server.Host 自研源码**；与 Romestead 官方无隶属或合作关系。

## 运行平台

- 官方专用服（App `4763510`）为 **Linux x86_64** depot，含 `linux64/*.so`
- **仅可在 Linux x86_64 上运行**（裸机、Docker、翼龙面板、WSL2 等 Linux 环境）
- **不支持**在原生 Windows 或 macOS 上启动 `dotnet ROM-Server.Host.dll` 开服
- 在 Windows 上可将本目录 DLL 仅用于**编译引用**；运行请使用 Linux 部署目录

## 本地准备步骤

1. 在**本目录**（`server/`，与 `ROM-Server.Host/` 同级）放入官方专用服文件
2. 确认至少存在以下文件（编译引用 + 运行加载）：

| 文件 | 用途 |
|------|------|
| `Server.dll` | 运行时由宿主加载（`Server.Program.Main`） |
| `CandideServer.dll` | 编译期引用 + 运行时加载 |
| `Shared.dll` | 编译期引用 |
| `LiteNetLib.dll` | 编译期引用 |
| `MonoGame.Framework.dll` | 编译期引用 |
| `RiptideNetworking.dll` | 编译期引用 |

3. 运行部署时还需完整专用服目录（如 `Content/`、`linux64/`、`config.json` 等），与官方包一致

## 获取方式（示例）

Steam App ID：**4763510**（Romestead Dedicated Server）

```bash
# SteamCMD 须指定 Linux 平台（在 Windows 上下载时尤其重要）
steamcmd +@sSteamCmdForcePlatformType linux +login anonymous \
  +app_license_request 4763510 \
  +app_update 4763510 validate \
  +quit
```

将下载结果中的专用服文件复制到本目录（或调整 `ROM-Server.Host.csproj` 中的 `HintPath` 指向你的路径）。

## 编译路径

`ROM-Server.Host.csproj` 默认引用：

```text
..\..\server\*.dll    # monorepo 中位于 src/ 子目录时
..\server\*.dll       # 本仓库作为独立 GitHub 根目录时（需自行修改 HintPath）
```

引用均设置 `Private=false`，**不会**将游戏 DLL 复制到构建输出。
