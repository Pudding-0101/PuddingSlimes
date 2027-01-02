# 安装、获取与升级

> **English**: [`INSTALL.en.md`](INSTALL.en.md) · 当前版本：**0.8.7**（`mod/mod_info.yaml`；需《眼冒金星！》DLC，构建测试游戏版本 766861）。
>
> 玩家先读这里；想看某版改了什么去 [`CHANGELOG.md`](CHANGELOG.md)，遇到具体报错去 [`SUPPORT.md`](SUPPORT.md)。

## 选一种获取方式

| 方式 | 适合谁 | 入口 |
|---|---|---|
| **Steam 创意工坊** | 只玩游戏、希望自动更新 | [Steam 创意工坊「史莱姆扩展包」](https://steamcommunity.com/sharedfiles/filedetails/?id=3860300081) |
| **GitHub Release 安装包** | 想离线保存或手动管理 | [PuddingSlimes-0.8.7.zip](https://github.com/Pudding-0101/PuddingSlimes/releases/download/v0.8.7/PuddingSlimes-0.8.7.zip) |
| **源码包 / 自行编译** | 想改代码或参与开发 | [PuddingSlimes-0.8.7-Source.zip](https://github.com/Pudding-0101/PuddingSlimes/releases/download/v0.8.7/PuddingSlimes-0.8.7-Source.zip) · [构建说明](../BUILD.md) |

**工坊版与本地版只能启用一份。** 同时启用会重复加载；切换前先在模组菜单停用另一份，再重启游戏。

## 安装步骤（本地版 / Release 包）

1. 退出游戏，备份存档。首次体验建议用新殖民地。
2. 打开 Windows 的「文档」文件夹，进入 `Klei\OxygenNotIncluded\mods\local`；没有 `mods` 或 `local` 就新建。
3. 升级时先把旧的 `PuddingSlimes` 文件夹移到 `mods` 目录**之外**，避免重复加载。
4. 把压缩包里的整个 `PuddingSlimes` 文件夹解压到 `local` 里。
   正确位置是 `mods\local\PuddingSlimes\mod.yaml`，同级应有 `PuddingSlimes.dll`。
5. 启动游戏，在「模组」中勾选 `slime | 史莱姆`，按提示重启。

随包安装说明（中英对照）见 [`mod/INSTALL.txt`](../mod/INSTALL.txt)；它也会随每次正式构建打进安装包。

## 升级与存档

- **升级前备份存档。** 建议先用存档副本测试，再继续主档。
- 旧测试版中的硝酸和独立尿素合成机已移除，旧档中的对应内容可能丢失；尿素改在**气体反应釜**合成，肥料订单请重新核对。
- 新地形（湿谷、硫磺海）只在**新开局**生成，旧地图保留原有地形。
- 更新后检查果冻和钛金焊接台的原料库存。
- 含模组物品/角色的存档在禁用模组后不保证可继续使用；卸载前请保留备份。

## 从这里开始

在**沙盒**里搜索「蓝史莱姆」，准备米虱或毛刺浆果，附近放一格超过 350 kg 的清水。选中它查看「水润」状态，打开图鉴了解其他品种、材料和食谱。救援剧情请从正常游戏流程体验——沙盒直接生成的角色不等同于剧情救援。

想查具体玩法（牧场、化学、酿造、贸易、皇族剧情、火箭），见[工坊介绍稿](workshop/Workshop-zh.md)与[网页百科](https://pudding-0101.github.io/PuddingSlimes-Wiki/)（默认跟随浏览器语言显示中文或英文）。

## 语言与社区译文

游戏内文字跟随游戏语言：简体中文环境显示中文，其他语言显示英文；玩家可提供 `.po` 译文包覆盖，缺译回退内置文本。配置目录与格式见[玩家翻译指南](../mod/translations/README.md)、[翻译模板](../mod/translations/template.pot)和[韩语示例](../tools/Localization/ko.example.po)。

## 卸载

1. 退出游戏，备份存档。
2. 工坊版：在 Steam 取消订阅；本地版：删除 `mods\local\PuddingSlimes` 文件夹。
3. 若存档里仍有模组物品或角色，请保留模组或继续使用备份存档。

## 校验

每个 GitHub Release 都附有 `SHA256SUMS.txt` 与 `runtime.json`，见 [`docs/releases/`](releases/) 对应版本目录；下载后可对照校验。
