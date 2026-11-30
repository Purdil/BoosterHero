# 일본어·중국어 Custom Character List

각 TXT는 실제 문자를 담은 UTF-8 파일입니다. BOM·줄바꿈·중복·제어 문자가 없으며, 대응하는 프로젝트 원본 폰트의 Unicode cmap에 존재하는 문자만 포함합니다.

| 파일 | 원본 폰트 | 문자 수 | 기본 범위 |
|---|---|---:|---|
| CustomCharacters_Japanese.txt | NotoSansJP-VariableFont_wght.ttf | 7,202 | Shift_JIS 기반 한자·가나 + 지원되는 추가 가나·문장부호·UI 기호 |
| CustomCharacters_Chinese_Simplified.txt | NotoSansSC-VariableFont_wght.ttf | 7,854 | GB2312 기반 간체 한자 + 지원되는 라틴 확장·문장부호·UI 기호 |
| CustomCharacters_Chinese_Traditional.txt | NotoSansTC-VariableFont_wght.ttf | 14,031 | Big5 기반 번체 한자 + 지원되는 주음부호·문장부호·UI 기호 |

세 파일 모두 ASCII 영문·숫자와 해당 폰트에 있는 전각/반각 문자를 포함합니다. 일본어와 중국어는 각 언어에 맞는 원본 폰트와 목록을 짝지어 사용합니다.

## Font Asset Creator에서 사용

1. Source Font File에 위 표의 해당 원본 폰트를 지정합니다.
2. Character Set을 **Characters from File**로 선택합니다.
3. Character File에 해당 TXT를 지정하고 Generate Font Atlas를 실행합니다.
4. 결과의 누락 문자 수와 생성된 글자 크기를 확인한 뒤 저장합니다.

Custom Characters의 Custom Character List 칸을 사용하는 경우에는 TXT 내용 전체를 복사하여 붙여 넣어도 됩니다. Unicode 범위 숫자를 붙여 넣는 파일이 아닙니다.

## 범위와 용량

이 목록은 번역문이 확정되지 않은 상태에서 사용할 넓은 기본 범위이며, 모든 유니코드 한자·인명·신자체·지역 확장 문자를 보장하는 목록은 아닙니다. 홍콩 광둥어 확장 문자, 희귀 한자, 이모지 등은 별도 확인이 필요합니다.

7천~1만4천 자를 한 장의 정적 아틀라스에 넣으면 글자가 작아지거나 일부가 들어가지 않을 수 있습니다. 최종 정적 아틀라스는 확정된 번역문에서 실제 사용하는 문자를 추출해 구성하는 편을 권장합니다. 전체 기본 범위를 유지하려면 Dynamic 폰트와 Multi Atlas Textures 사용도 고려하세요. 번역문과 사용자 닉네임은 범위가 다를 수 있습니다.

원본 폰트의 cmap 대응 여부를 검증했습니다. Unity의 FontEngine 렌더링·아틀라스 패킹·모바일 표시까지 검증한 결과는 아닙니다. 기존 SDF 에셋은 변경하지 않았습니다.

재생성 소스: `ArtSource/Fonts/generate_character_lists.py`.
문자 수·제외 코드포인트 보고서: `ArtSource/Fonts/character-list-report.json`.

공식 사용 안내: https://docs.unity.cn/Packages/com.unity.textmeshpro@3.2/manual/FontAssetsCreator.html
