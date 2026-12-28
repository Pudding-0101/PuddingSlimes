# Pudding Slimes 번역 안내

게임을 한국어로 설정하고 게임을 종료한 뒤 아래 폴더에 **ko.po**를 저장하세요. 폴더가 없으면 만드세요.

    <OxygenNotIncluded>/mods/config/PuddingSlimes/translations/ko.po

여기서 <OxygenNotIncluded>는 게임 저장 데이터 폴더입니다. Windows에서는 보통 문서의 Klei/OxygenNotIncluded 폴더에 있습니다. 창작마당 구독 폴더의 파일은 업데이트할 때 사라질 수 있습니다. 파일을 저장한 뒤 게임을 다시 시작하세요.

## 번역하기

1. 처음 시작한다면 제공된 ko.po를 열거나 template.pot를 복사하여 ko.po로 저장하세요. Poedit 또는 UTF-8 텍스트 편집기를 사용할 수 있습니다.
2. msgctxt는 고유 키이며 msgid는 영어 원문입니다. 둘 다 그대로 두고 msgstr에만 번역을 입력하세요. 같은 영어 단어라도 문맥에 따라 번역이 다릅니다. 예를 들어 Slime은 생물, 결정 또는 점액을 뜻합니다.
3. {0}, {1:N0}, [Vale] 같은 서식과 백과사전 링크는 철자와 개수를 유지하세요. 어순에 따라 위치를 바꿔도 됩니다. 태그 순서, 줄바꿈 \n, 따옴표 \" 및 앞뒤 공백도 확인하세요.
4. 빈 항목과 검토 중인 fuzzy 항목은 무시합니다. 원문이 바뀌었거나 서식이 잘못된 항목도 건너뜁니다. 나머지는 계속 적용됩니다. 단수형 항목만 지원하며 파일 크기 제한은 8 MiB입니다.

예를 들어 Strength +{0}의 msgstr에는 "힘 +{0}"을 입력합니다. [Vale]은 번역하거나 지우지 마세요.

한국어 설정이 ko_klei라면 사용자 폴더의 ko_klei.po, ko.po, 모드 폴더의 ko_klei.po, ko.po 순으로 **항목별로** 찾습니다. 없으면 영어로 표시됩니다. 중국어 사용자는 중국어로 표시됩니다. 게임 본편과 동영상은 번역 파일의 영향을 받지 않습니다. 오류가 있으면 Player.log에서 [PuddingSlimes]를 검색하세요.

## Other languages

Set the game language, close the game, then save a UTF-8 copy of template.pot as e.g. fr.po in your save-data folder under mods/config/PuddingSlimes/translations. Restart the game after edits. Use lowercase names with underscores, e.g. pt_br.po. Only change msgstr, keeping the exact msgctxt and English msgid. Preserve the number and spelling of format slots, markup and [Codex] tokens. Missing or rejected translations fall through to less specific player files, then bundled files, then built-in Chinese for Chinese locales or English otherwise. The mod never imports these files into the game's global string database.

## 中文说明

在存档目录的 mods/config/PuddingSlimes/translations 下保存 UTF-8 译文，重启游戏生效。简体中文可用 zh.po 或 zh_klei.po。仅编辑 msgstr，保留键、英文原文、参数、格式及百科链接。允许只翻译一部分。相同目录内具体地区或版本优先，玩家目录优先于模组目录。缺译时中文环境使用内置中文，其余语言使用内置英文。视频继续使用原有中英版本。
