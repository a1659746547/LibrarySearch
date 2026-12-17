# LibrarySearch

[![Release](https://img.shields.io/github/v/release/a1659746547/LibrarySearch?style=flat-square&label=release)](https://github.com/a1659746547/LibrarySearch/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/a1659746547/LibrarySearch/total?style=flat-square&label=downloads)](https://github.com/a1659746547/LibrarySearch/releases)
[![Altium Designer](https://img.shields.io/badge/Altium%20Designer-18--26-4c566a?style=flat-square)](#支持版本)
[![License](https://img.shields.io/github/license/a1659746547/LibrarySearch?style=flat-square)](LICENSE)

Altium Designer 开源元件库插件。在设计界面内搜索在线元件和本地库，获取原理图符号、PCB 封装及 3D 模型，直接放入当前设计。

[下载最新版](https://github.com/a1659746547/LibrarySearch/releases/latest) · [官网](https://ad.kn21.xyz/download.html) · [更新记录](CHANGELOG.md) · [反馈问题](https://github.com/a1659746547/LibrarySearch/issues) · [赞助开发](https://ad.kn21.xyz/sponsor.html) · [English](README.en.md)

---

## 功能概览

<table>
  <tr>
    <td width="330" align="center" valign="middle">
      <a href="docs/images/librarysearch.png">
        <img src="docs/images/librarysearch-preview.png" alt="LibrarySearch 元件搜索面板" width="300">
      </a>
    </td>
    <td valign="top">
      <p><strong>在线库搜索与放置</strong><br/>按厂商料号、制造商或立创商城 C 编号检索元件，获取原理图符号、PCB 封装与 3D STEP 模型并放入当前图纸。</p>
      <p><strong>3D 模型处理与对齐</strong><br/>转换时自动移除 EasyEDA / LCEDA 3D 模型上的水印标志，并校准旋转后的 Z 轴高度与 XY 平面位置。</p>
      <p><strong>本地库检索</strong><br/>扫描本地 <code>.SchLib</code>、<code>.PcbLib</code> 和 <code>.IntLib</code> 文件，支持中文 GBK 描述还原，无需逐个打开库文件查找。</p>
      <p><strong>已下载与工程总库</strong><br/>复用已下载元件并按需补齐 3D 模型，为工程维护独立的配套库文件，不覆写手动编辑过的外部库。详见 <a href="plugin/docs/已下载总库说明.md">已下载总库说明</a>。</p>
    </td>
  </tr>
</table>

## 安装和使用

1. 从 [GitHub Releases](https://github.com/a1659746547/LibrarySearch/releases/latest) 或 [官网](https://ad.kn21.xyz/download.html) 下载 `LibrarySearch-x.y.z.zip` 并完整解压。
2. 保存工程并关闭所有 Altium Designer 窗口，运行 **`Install.cmd`**，按提示选择目标 AD 版本。
3. 重新打开 Altium Designer，从 **`Panels → LibrarySearch`** 打开面板即可搜索并放置元件。

覆盖升级直接运行新版 `Install.cmd`，原有缓存和设置会保留。已下载的旧元件如需更新为新版 3D 模型，在「已下载」中右键选择「重新获取」即可。

> [!IMPORTANT]
> 投板前请按器件规格书核对符号引脚、封装焊盘及 3D 模型方向。

## 支持版本

统一安装器适用于 Windows x64，不需要安装开发 SDK：

| Altium Designer 版本 | 运行环境 |
| :--- | :--- |
| AD 18 / 19 / 20 / 21 / 22 / 23 / 24 | .NET Framework 4.8+ |
| AD 25 | .NET 6 Windows（AD 自带） |
| AD 26.0 – 26.11 | .NET 8 Windows（AD 自带） |
| AD 26.12+（含 Agile 版） | .NET 10 Windows（AD 自带） |

Rust 转换器依赖 Microsoft Visual C++ x64 运行库。

## 源码结构

| 目录 | 说明 |
| :--- | :--- |
| `plugin/src` | 搜索、缓存、面板、设置、下载和更新逻辑 |
| `plugin/host-source` | 适配不同 AD 接口的宿主插件源码 |
| `converter/easyeda2altium-*` | Rust 主转换器、3D 处理、长孔修复及本地索引 |
| `converter/dependencies/altiumrs-*` | 随仓库提供的修改版 Altium 文件读写库 |
| `tools` | 多版本构建、打包和验证脚本 |
| `plugin/tests` | 面板、搜索、缓存、安装兼容性等回归测试 |
| `compatibility` | 程序集基线和接口校验信息 |

构建步骤见 [BUILDING.md](BUILDING.md)，变更记录见 [CHANGELOG.md](CHANGELOG.md)。

## 数据与致谢

在线元件按需获取自嘉立创EDA / EasyEDA。仓库不包含供应商元件数据库、用户工程、私有缓存或 Altium SDK，软件开源许可不代表第三方元件数据的再分发授权。LibrarySearch 不是 Altium 或嘉立创EDA 的官方插件。

参考与基础项目：

- [korbin/easyeda2altium](https://github.com/korbin/easyeda2altium)：在线元件获取、EasyEDA 数据解析及 Altium 符号/封装转换基础。
- [korbin/altiumrs](https://github.com/korbin/altiumrs)：Altium 文件读写基础，保留 [issus/altiumrs](https://github.com/issus/altiumrs) 上游元数据说明。
- [uPesy/easyeda2kicad.py](https://github.com/uPesy/easyeda2kicad.py)：EasyEDA shape / pin 数据格式参考。

具体来源和许可证说明见 [SOURCE_ORIGINS.md](SOURCE_ORIGINS.md) 与 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

## 开源许可

LibrarySearch 原创代码采用 [MIT](LICENSE) 许可。第三方代码及兼容性基线保留各自的许可证与来源说明。
