# Pudding Slimes 外部翻译维护

项目使用 .NET 8 SDK 自带的 Roslyn 解析源码。完整构建和 -OfflineChecks 都会自动提取、回读、校验并打包。正式构建还会把 sources.po 作为 PuddingSlimes.sources.po 嵌入 DLL。模组的 translations 目录只放 template.pot、README.md 与已确认发布的语言包。不要把 sources.po、ko.example.po 或自动生成的测试译文放进去。

## 在工程根目录运行

```powershell
$dotnet = "$env:LOCALAPPDATA/Microsoft/dotnet/dotnet.exe"
if (!(Test-Path -LiteralPath $dotnet)) { $dotnet = (Get-Command dotnet).Source }
& $dotnet build tools/Localization/Translations.csproj --artifacts-path build/translation-tools -c Release
$tool = "build/translation-tools/bin/Translations/release/Translations.dll"
& $dotnet $tool export
& $dotnet $tool merge tools/Localization/ko.example.po build/ko.po ko
& $dotnet $tool check build/ko.po
& $dotnet $tool merge build/ko.po build/ko-next.po ko
```

- merge 后跟已有译文、全新输出文件、语言代码。使用 - 代替已有译文可生成完全空白的 PO。输出文件已存在时停止，以保护译者原稿。保留旧文件的独立备份，工具只迁移带上下文的单数译文，不迁移自定义注释。
- 相同键的英文本变动或参数不匹配时保留旧译并标 fuzzy。已删除的条目写为 #~，译者确认后再处理。检查失败返回非零。check 的有效覆盖率不含空白、fuzzy 和校验失败项。上游改动涉及示例时也要复核 ko.example.po。
- 同步维护 tools/Localization/sources.po 和 mod/translations/template.pot。前者保存双语对和上下文历史。原文整体搬家或行号变化不会换键。只改一种语言且能唯一匹配时沿用原键。两侧同时重写或出现歧义会分配新键，旧译进入待人工对照的废弃区。仓库若忽略 *.po，请显式纳入索引和示例。
- 普通文本用 SlimeText.Pick(中文, 英文)，动态文本用 SlimeText.Fmt(中文格式, 英文格式, 参数...)。新增有限数据表须同步调整 Extract.cs 的 Tables 或 Direct。不要把用户输入、运行时数值或翻译过的名称作为键。百科应在原文中写明 [Token]，避免替换译后的自然语言来制作链接。
- 玩家目录先于随包目录，每层由具体变体逐项回退到基础语言。单独提供 ko.po 即支持 ko_klei。游戏语言和 mods 根目录分别取自 Localization.GetCurrentLanguageCode() 与 KMod.Manager.GetDirectory()。启动时加载，不做运行时热重载。仅查找本模组索引，不调用全局语言覆盖接口。
- 翻译按英文原文检查参数、格式、方括号链接和标签。只接受 UTF-8，可带 BOM。每个文件上限 8 MiB，每个字段上限 32768 个字符。相同文件内重复键整组拒绝。未支持复数 msgid_plural 或 msgstr[n]。

## 验证

测试入口 tests/Localization/TranslationTests.cs 使用实际语言、解析与选择代码，只模拟游戏偏好、日志和 mods 路径。build.ps1 会分别执行中英文游戏 API 检查。tools/verify-offline.ps1 同时核验模板、说明和随包语言文件的哈希。实机验证时关注开局界面、化学、仿生、百科链接、中文设置和视频回退，结束后保留玩家原始译文。

